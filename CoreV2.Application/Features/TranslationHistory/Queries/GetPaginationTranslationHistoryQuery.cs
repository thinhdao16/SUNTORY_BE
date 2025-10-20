using AutoMapper;
using CoreV2.Application.Features.TranslationHistory.Predicates;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Translation;
using MediatR;

namespace CoreV2.Application.Features.TranslationHistory.Queries
{
    public class GetPaginationTranslationHistoryQuery : BasePaginationQuery, IRequest<Paged<List<TranslationHistoryListModel>>>
    {
        public class GetPaginationTranslationHistoryQueryHandler : IRequestHandler<GetPaginationTranslationHistoryQuery, Paged<List<TranslationHistoryListModel>>>
        {
            private readonly ITranslationHistoryRepository _translationHistoryRepository;
            private readonly IMapper _mapper;

            public GetPaginationTranslationHistoryQueryHandler(ITranslationHistoryRepository translationHistoryRepository,
                IMapper mapper)
            {
                _translationHistoryRepository = translationHistoryRepository;
                _mapper = mapper;
            }

            public async Task<Paged<List<TranslationHistoryListModel>>> Handle(GetPaginationTranslationHistoryQuery query, CancellationToken cancellationToken)
            {
                var predicate = TranslationHistoryPredicate.UserTranslationHistoryFilter(query.UserId, query);

                var paged = await _translationHistoryRepository.GetPagination(
                    filter: predicate,
                    orderBy: a => a.OrderByDescending(c => c.CreateDate),
                    pageNumber: query.PageNumber,
                    pageSize: query.PageSize);

                var translationHistories = paged.ProjectToList<Domain.Entities.TranslationHistory, TranslationHistoryListModel>(_mapper.ConfigurationProvider);

                return translationHistories;
            }
        }
    }
} 