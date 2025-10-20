using CoreV2.Application.Features.Language.Predicates;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Validations.Common;
using MediatR;
using Microsoft.AspNetCore.Http;

namespace CoreV2.Application.Features.Language.Commands
{
    public class DeleteLanguageCommand : BaseFields, IRequest<ulong>
    {
        [RequireIdValidation(ErrorMessage = "Please select a language")]
        public required ulong Id { get; set; }

        public class DeleteLanguageCommandHandler : IRequestHandler<DeleteLanguageCommand, ulong>
        {
            private readonly ILanguageRepository _languageRepository;
            private readonly IUnitOfWork _unitOfWork;

            public DeleteLanguageCommandHandler(ILanguageRepository languageRepository,
                IUnitOfWork unitOfWork)
            {
                _languageRepository = languageRepository;
                _unitOfWork = unitOfWork;
            }

            public async Task<ulong> Handle(DeleteLanguageCommand command, CancellationToken cancellationToken)
            {
                var predicate = LanguagePredicate.BaseCommandFilter(command.Id, command);
                var language = await _languageRepository.GetOne(filter: predicate);

                if (language == null)
                {
                    throw new BadHttpRequestException("This language is not valid");
                }

                var dateNow = UtilsHelper.DateNow();

                language.Status = Convert.ToInt32(AppEnums.NormalStatus.Remove);
                language.DeleteDate = dateNow;
                language.DeleteUser = command.UserId;

                _languageRepository.Update(language);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return language.Id;
            }
        }
    }
}

