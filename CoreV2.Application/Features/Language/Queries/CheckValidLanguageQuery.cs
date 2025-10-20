using CoreV2.Application.Features.Language.Predicates;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.AspNetCore.Http;

namespace CoreV2.Application.Features.Language.Queries
{
    public class CheckValidLanguageQuery : BaseDetailQuery, IRequest<bool>
    {
        public class CheckValidLanguageQueryHandler : IRequestHandler<CheckValidLanguageQuery, bool>
        {
            private readonly ILanguageRepository _languageRepository;

            public CheckValidLanguageQueryHandler(ILanguageRepository languageRepository)
            {
                _languageRepository = languageRepository;
            }

            public async Task<bool> Handle(CheckValidLanguageQuery query, CancellationToken cancellationToken)
            {
                var predicate = LanguagePredicate.BaseQueryFilter(query.Id, query);
                var language = await _languageRepository.GetOne(filter: predicate);

                if (language == null)
                {
                    throw new BadHttpRequestException("This language is not valid");
                }

                return language != null;
            }
        }
    }
}

