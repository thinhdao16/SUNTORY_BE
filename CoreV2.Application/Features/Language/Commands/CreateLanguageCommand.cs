using AutoMapper;
using CoreV2.Application.Features.Language.Queries;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Language;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Language.Commands
{
    public class CreateLanguageCommand : BaseFields, IRequest<LanguageModel>
    {
        [Required(ErrorMessage = "Please enter the language code")]
        public required string Code { get; set; }

        [Required(ErrorMessage = "Please enter the language name")]
        public required string Name { get; set; }

        public string? Image { get; set; }
        public int OrderView { get; set; }
        public AppEnums.NormalStatus Status { get; set; }

        public class CreateLanguageCommandHandler : IRequestHandler<CreateLanguageCommand, LanguageModel>
        {
            private readonly ILanguageRepository _languageRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;
            private readonly IMediator _mediator;

            public CreateLanguageCommandHandler(ILanguageRepository languageRepository,
                IUnitOfWork unitOfWork,
                IMapper mapper,
                IMediator mediator)
            {
                _languageRepository = languageRepository;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
                _mediator = mediator;
            }

            public async Task<LanguageModel> Handle(CreateLanguageCommand command, CancellationToken cancellationToken)
            {
                command.Code = await _mediator.Send(new GenerateCodeLanguageQuery { Code = command.Code.Trim() }, cancellationToken);

                var dateNow = UtilsHelper.DateNow();

                var language = new Domain.Entities.Language
                {
                    Code = command.Code.Trim(),
                    Name = command.Name.Trim(),
                    Image = command.Image?.Trim(),
                    OrderView = command.OrderView,
                    Status = Convert.ToInt32(command.Status),
                    CreateDate = dateNow,
                    CreateUser = command.UserId,
                };

                _languageRepository.Add(language);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return _mapper.Map<LanguageModel>(language);
            }
        }
    }
}

