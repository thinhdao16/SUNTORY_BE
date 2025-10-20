using AutoMapper;
using CoreV2.Application.Features.Language.Predicates;
using CoreV2.Application.Features.Language.Queries;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Language;
using CoreV2.Domain.Validations.Common;
using MediatR;
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Language.Commands
{
    public class UpdateLanguageCommand : BaseFields, IRequest<LanguageModel>
    {
        [RequireIdValidation(ErrorMessage = "Please select a language")]
        public required ulong Id { get; set; }

        [Required(ErrorMessage = "Please enter the language code")]
        public required string Code { get; set; }

        [Required(ErrorMessage = "Please enter the language name")]
        public required string Name { get; set; }

        public string? Image { get; set; }
        public int OrderView { get; set; }
        public AppEnums.NormalStatus Status { get; set; }

        public class UpdateLanguageCommandHandler : IRequestHandler<UpdateLanguageCommand, LanguageModel>
        {
            private readonly ILanguageRepository _languageRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;
            private readonly IMediator _mediator;

            public UpdateLanguageCommandHandler(ILanguageRepository languageRepository,
                IUnitOfWork unitOfWork,
                IMapper mapper,
                IMediator mediator)
            {
                _languageRepository = languageRepository;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
                _mediator = mediator;
            }

            public async Task<LanguageModel> Handle(UpdateLanguageCommand command, CancellationToken cancellationToken)
            {
                var predicate = LanguagePredicate.BaseCommandFilter(command.Id, command);
                var language = await _languageRepository.GetOne(filter: predicate);

                if (language == null)
                {
                    throw new BadHttpRequestException("This language is not valid");
                }

                command.Code = await _mediator.Send(new GenerateCodeLanguageQuery
                {
                    Id = command.Id,
                    Code = command.Code.Trim(),
                }, cancellationToken);

                var dateNow = UtilsHelper.DateNow();

                language.Code = command.Code.Trim();
                language.Name = command.Name.Trim();
                language.Image = command.Image?.Trim();
                language.OrderView = command.OrderView;
                language.Status = Convert.ToInt32(command.Status);
                language.UpdateDate = dateNow;
                language.UpdateUser = command.UserId;

                _languageRepository.Update(language);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return _mapper.Map<LanguageModel>(language);
            }
        }
    }
}

