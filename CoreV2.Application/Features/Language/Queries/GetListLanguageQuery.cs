using AutoMapper;
using AutoMapper.QueryableExtensions;
using CoreV2.Application.Features.Language.Predicates;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Language;
using MediatR;

namespace CoreV2.Application.Features.Language.Queries
{
    public class GetListLanguageQuery : BaseFields, IRequest<List<LanguageListModel>>
    {
        public class GetListLanguageQueryHandler : IRequestHandler<GetListLanguageQuery, List<LanguageListModel>>
        {
            private readonly ILanguageRepository _languageRepository;
            private readonly IMapper _mapper;

            public GetListLanguageQueryHandler(ILanguageRepository languageRepository,
                IMapper mapper)
            {
                _languageRepository = languageRepository;
                _mapper = mapper;
            }

            public async Task<List<LanguageListModel>> Handle(GetListLanguageQuery query, CancellationToken cancellationToken)
            {
                var predicate = LanguagePredicate.BaseQueryFilter(0, query);

                var languages = _languageRepository.Get(filter: predicate,
                        orderBy: a => a.OrderBy(c => c.Status).OrderBy(c => c.Name))
                    .ProjectTo<LanguageListModel>(_mapper.ConfigurationProvider)
                    .ToList();

                return _mapper.Map<List<LanguageListModel>>(languages);
            }
        }
    }
}

