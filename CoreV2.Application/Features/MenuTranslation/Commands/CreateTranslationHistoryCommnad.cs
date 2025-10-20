using System.ComponentModel.DataAnnotations;
using System.Collections.Concurrent;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Swashbuckle.AspNetCore.Annotations;
using CoreV2.Domain.Entities;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.MenuTranslation;
using AutoMapper;
using CoreV2.Application.Services;
using CoreV2.Application.Features.LLM.Command;
using CoreV2.Application.Features.S3.Commands;

namespace CoreV2.Application.Features.MenuTranslation.Commands
{
    public class CreateTranslationHistoryCommand : IRequest<MenuTranslationHistoryModel>
    {
        [Required]
        public IFormFile File { get; set; }
        [Required]
        [SwaggerIgnore]
        public ulong UserId { get; set; }
    }

    public class CreateTranslationHistoryCommandHandler : IRequestHandler<CreateTranslationHistoryCommand, MenuTranslationHistoryModel>
    {
        private readonly IMenuTranslationRepository _menuTranslationRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMediator _mediator;
        private readonly IMapper _mapper;
        private readonly IS3Service _s3Service;
        private readonly IServiceScopeFactory _serviceScopeFactory;
        private readonly IMenuTranslationHubContext _hubContext;
        public CreateTranslationHistoryCommandHandler(
            IMenuTranslationRepository menuTranslationRepository,
            IUnitOfWork unitOfWork,
            IMediator mediator,
            IMapper mapper,
            IS3Service s3Service,
            IServiceScopeFactory serviceScopeFactory,
            IMenuTranslationHubContext hubContext)
        {
            _menuTranslationRepository = menuTranslationRepository;
            _unitOfWork = unitOfWork;
            _mediator = mediator;
            _mapper = mapper;
            _s3Service = s3Service;
            _serviceScopeFactory = serviceScopeFactory;
            _hubContext = hubContext;
        }

        public async Task<MenuTranslationHistoryModel> Handle(CreateTranslationHistoryCommand command, CancellationToken cancellationToken)
        {
            // Create S3 File Info
            var s3FileInfo = await _mediator.Send(new CreateS3FileInfoCommand
            {
                File = command.File,
                UserId = command.UserId
            });

            if (s3FileInfo == null)
            {
                throw new Exception("Failed to create S3 File Info");
            }

            // Get presigned url
            var url = _s3Service.GetFriendlyUrl(s3FileInfo.S3Key, cancellationToken);

            if (string.IsNullOrWhiteSpace(url))
            {
                throw new Exception("Failed to get url");
            }

            // LLM Menu Extraction
            var menuExtraction = await _mediator.Send(new MenuExtractionCommand
            {
                ImageUrl = url
            }, cancellationToken);

            if (menuExtraction == null)
            {
                throw new Exception("Failed to get menu extraction");
            }

            if (menuExtraction.data.Any())
            {
                // Create Menu Translation History
                var menuTranslationHistory = new MenuTranslationHistory
                {
                    FileInfoId = s3FileInfo.Id,
                    UserId = command.UserId,
                    Status = (int)AppEnums.NormalStatus.Active,
                    CreateDate = DateTime.UtcNow,
                    CreateUser = command.UserId,
                };
                _menuTranslationRepository.Add(menuTranslationHistory);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                // Run background with SemaphoreSlim to control the number of concurrent tasks
                _ = Task.Run(async () =>
                {
                    try
                    {
                        Console.WriteLine($"Starting background processing for {menuExtraction.data.Count()} items");

                        var foodList = new ConcurrentBag<Domain.Entities.Food>();
                        var processedCount = 0;
                        var errorCount = 0;

                        // Use SemaphoreSlim to control the number of concurrent tasks
                        using var semaphore = new SemaphoreSlim(3, 3); // Limit 3 concurrent tasks

                        var tasks = menuExtraction.data.Select(async (item) =>
                        {
                            await semaphore.WaitAsync(cancellationToken);
                            try
                            {
                                // Create new scope for each task to avoid disposed IServiceProvider
                                using var scope = _serviceScopeFactory.CreateScope();
                                var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
                                var comfyService = scope.ServiceProvider.GetRequiredService<IComfyService>();

                                var generateDescription = await mediator.Send(new GenerateDescriptionCommand
                                {
                                    name = item.name,
                                    price = item.price,
                                    currency = item.currency,
                                    description = item.description,
                                    category = item.category,
                                    cultural_style = null,
                                    country = null
                                }, cancellationToken);

                                if (generateDescription == null)
                                {
                                    Interlocked.Increment(ref errorCount);
                                    await _hubContext.SendToGroupAsync($"MenuTranslation_{menuTranslationHistory.Id}_food_image", "FoodImageGenerated", new
                                    {
                                        MenuId = menuTranslationHistory.Id,
                                        Success = false,
                                    }, cancellationToken);
                                    return;
                                }

                                var comfyImage = await comfyService.GenerateImageAsync(generateDescription.data.prompt_ready);
                                if (string.IsNullOrWhiteSpace(comfyImage))
                                {
                                    Interlocked.Increment(ref errorCount);
                                    await _hubContext.SendToGroupAsync($"MenuTranslation_{menuTranslationHistory.Id}_food_image", "FoodImageGenerated", new
                                    {
                                        MenuId = menuTranslationHistory.Id,
                                        Success = false,
                                    }, cancellationToken);
                                    return;
                                }

                                // Create Food
                                var food = new Domain.Entities.Food
                                {
                                    Name = item.name,
                                    Description = generateDescription.data.description,
                                    ImageUrl = comfyImage,
                                    CreateDate = DateTime.UtcNow,
                                    CreateUser = command.UserId,
                                    HistoryId = menuTranslationHistory.Id,
                                    Price = item.price,
                                    Calories = 0,
                                    Fat = 0,
                                    Carbohydrates = 0,
                                    Fiber = 0,
                                    Sugar = 0,
                                };
                                foodList.Add(food);
                                Interlocked.Increment(ref processedCount);
                                // Send message to client
                                await _hubContext.SendToGroupAsync($"MenuTranslation_{menuTranslationHistory.Id}_food_image", "FoodImageGenerated", new
                                {
                                    MenuId = menuTranslationHistory.Id,
                                    Success = true,
                                }, cancellationToken);
                                Console.WriteLine($"Successfully processed: {item.name} ({processedCount}/{menuExtraction.data.Count()})");
                            }
                            catch (Exception ex)
                            {
                                Console.WriteLine($"Error processing item {item.name}: {ex.Message}");
                            }
                            finally
                            {
                                semaphore.Release();
                            }
                        });

                        // Wait for all tasks to complete
                        await Task.WhenAll(tasks);

                        // Save all foods to database at once using new scope
                        if (foodList.Count > 0)
                        {
                            using var scope = _serviceScopeFactory.CreateScope();
                            var foodRepository = scope.ServiceProvider.GetRequiredService<IFoodRepository>();
                            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

                            await foodRepository.AddRangeAsync(foodList.ToList(), cancellationToken);
                            await unitOfWork.SaveChangesAsync(cancellationToken);
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Background task error: {ex.Message}");
                        Console.WriteLine($"Stack trace: {ex.StackTrace}");
                    }
                }, cancellationToken);

                var menuTranslationHistoryModel = _mapper.Map<MenuTranslationHistoryModel>(menuTranslationHistory);
                menuTranslationHistoryModel.TotalFood = menuExtraction.data.Count();
                return menuTranslationHistoryModel;
            }
            return null;
        }
    }
}