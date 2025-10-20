using CoreV2.Application.Features.Language.Predicates;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Language;
using MediatR;

namespace CoreV2.Application.Features.Language.Queries
{
    public class GetDetailLanguageQuery : BaseDetailQuery, IRequest<LanguageModel>
    {
        public class GetDetailLanguageQueryHandler : IRequestHandler<GetDetailLanguageQuery, LanguageModel>
        {
            private readonly ILanguageRepository _languageRepository;

            public GetDetailLanguageQueryHandler(ILanguageRepository languageRepository)
            {
                _languageRepository = languageRepository;
            }

            public async Task<LanguageModel> Handle(GetDetailLanguageQuery query, CancellationToken cancellationToken)
            {
                var predicate = LanguagePredicate.BaseQueryFilter(query.Id, query);
                var language = await _languageRepository.GetOne<LanguageModel>(filter: predicate);

                return language;
            }
        }
    }
}

