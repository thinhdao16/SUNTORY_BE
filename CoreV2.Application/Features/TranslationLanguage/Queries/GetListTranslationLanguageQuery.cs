using AutoMapper;
using AutoMapper.QueryableExtensions;
using CoreV2.Application.Features.TranslationLanguage.Predicates;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Filters.TranslationLanguage;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Translation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CoreV2.Application.Features.TranslationLanguage.Queries
{
    public class GetListTranslationLanguageQuery : BaseFields, IRequest<List<TranslationLanguageListModel>>
    {
        public class GetListTranslationLanguageQueryHandler : IRequestHandler<GetListTranslationLanguageQuery, List<TranslationLanguageListModel>>
        {
            private readonly ITranslationLanguageRepository _translationLanguageRepository;
            private readonly IMapper _mapper;

            public GetListTranslationLanguageQueryHandler(ITranslationLanguageRepository translationLanguageRepository,
                IMapper mapper)
            {
                _translationLanguageRepository = translationLanguageRepository;
                _mapper = mapper;
            }

            public async Task<List<TranslationLanguageListModel>> Handle(GetListTranslationLanguageQuery query, CancellationToken cancellationToken)
            {
                var predicate = TranslationLanguagePredicate.BaseQueryFilter(_mapper.Map<TranslationLanguageQueryFilter>(query));

                var translationLanguages = await _translationLanguageRepository.Get(filter: predicate,
                        orderBy: a => a.OrderBy(c => c.OrderView).ThenBy(c => c.Name))
                    .ProjectTo<TranslationLanguageListModel>(_mapper.ConfigurationProvider)
                    .ToListAsync();

                return translationLanguages;
            }
        }
    }
} 