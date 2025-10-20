using MediatR;
using CoreV2.Application.Repositories.Base;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Constants;
using System.ComponentModel.DataAnnotations;
using Swashbuckle.AspNetCore.Annotations;

namespace CoreV2.Application.Features.FoodComponent.Commands
{
    public class CreateFoodComponentCommand : IRequest<Domain.Entities.FoodComponent>
    {
        [Required]
        [SwaggerIgnore]
        public ulong UserId { get; set; }
        [Required]
        public ulong FoodId { get; set; }
        public string Name { get; set; }

        public class CreateFoodComponentCommandHandler : IRequestHandler<CreateFoodComponentCommand, Domain.Entities.FoodComponent>
        {
            private readonly IUnitOfWork _unitOfWork;
            private readonly IFoodComponentRepository _foodComponentRepository;

            public CreateFoodComponentCommandHandler(IUnitOfWork unitOfWork, IFoodComponentRepository foodComponentRepository)
            {
                _unitOfWork = unitOfWork;
                _foodComponentRepository = foodComponentRepository;
            }
            public async Task<Domain.Entities.FoodComponent> Handle(CreateFoodComponentCommand request, CancellationToken cancellationToken)
            {
                var foodComponent = new Domain.Entities.FoodComponent
                {
                    FoodId = request.FoodId,
                    Name = request.Name,
                    Status = (int)AppEnums.NormalStatus.Active,
                    CreateDate = DateTime.UtcNow,
                    CreateUser = request.UserId,
                };
                _foodComponentRepository.Add(foodComponent);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return foodComponent;
            }
        }
    }
}