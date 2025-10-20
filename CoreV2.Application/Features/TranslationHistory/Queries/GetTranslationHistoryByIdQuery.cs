using AutoMapper;
using CoreV2.Application.Features.TranslationHistory.Predicates;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Translation;
using MediatR;

namespace CoreV2.Application.Features.TranslationHistory.Queries
{
    public class GetTranslationHistoryByIdQuery : BaseFields, IRequest<TranslationHistoryListModel?>
    {
        public ulong Id { get; set; }

        public class GetTranslationHistoryByIdQueryHandler : IRequestHandler<GetTranslationHistoryByIdQuery, TranslationHistoryListModel?>
        {
            private readonly ITranslationHistoryRepository _translationHistoryRepository;
            private readonly IMapper _mapper;

            public GetTranslationHistoryByIdQueryHandler(ITranslationHistoryRepository translationHistoryRepository,
                IMapper mapper)
            {
                _translationHistoryRepository = translationHistoryRepository;
                _mapper = mapper;
            }

            public async Task<TranslationHistoryListModel?> Handle(GetTranslationHistoryByIdQuery query, CancellationToken cancellationToken)
            {
                var predicate = TranslationHistoryPredicate.BaseQueryFilter(query.Id, query);
                
                var translationHistory = await _translationHistoryRepository.GetOne(predicate);

                if (translationHistory == null)
                {
                    return null;
                }

                // Kiểm tra quyền truy cập - chỉ cho phép user lấy translation history của chính mình
                if (translationHistory.UserId != query.UserId)
                {
                    return null;
                }

                return _mapper.Map<TranslationHistoryListModel>(translationHistory);
            }
        }
    }
} 