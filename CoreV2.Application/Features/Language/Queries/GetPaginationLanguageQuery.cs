using AutoMapper;
using CoreV2.Application.Features.Language.Predicates;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Language;
using MediatR;

namespace CoreV2.Application.Features.Language.Queries
{
    public class GetPaginationLanguageQuery : BasePaginationQuery, IRequest<Paged<List<LanguageListModel>>>
    {
        public class GetPaginationLanguageQueryHandler : IRequestHandler<GetPaginationLanguageQuery, Paged<List<LanguageListModel>>>
        {
            private readonly ILanguageRepository _languageRepository;
            private readonly IMapper _mapper;

            public GetPaginationLanguageQueryHandler(ILanguageRepository languageRepository,
                IMapper mapper)
            {
                _languageRepository = languageRepository;
                _mapper = mapper;
            }

            public async Task<Paged<List<LanguageListModel>>> Handle(GetPaginationLanguageQuery query, CancellationToken cancellationToken)
            {
                var predicate = LanguagePredicate.BaseQueryFilter(0, query);

                var paged = await _languageRepository.GetPagination(
                    filter: predicate,
                    orderBy: a => a.OrderBy(c => c.Status).OrderBy(c => c.Name),
                    pageNumber: query.PageNumber,
                    pageSize: query.PageSize);

                var languages = paged.ProjectToList<Domain.Entities.Language, LanguageListModel>(_mapper.ConfigurationProvider);

                return languages;
            }
        }
    }
}

