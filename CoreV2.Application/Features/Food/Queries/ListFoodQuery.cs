using CoreV2.Domain.Models.Common;
using MediatR;
using AutoMapper;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Filters.Food;
using CoreV2.Domain.Constants;
using System.ComponentModel.DataAnnotations;
using Swashbuckle.AspNetCore.Annotations;
using CoreV2.Domain.Models.Food;
using CoreV2.Application.Features.Food.Predicates;

namespace CoreV2.Application.Features.Food.Queries
{
    public class ListFoodQuery : BasePaginationQuery, IRequest<Paged<List<FoodModel>>>
    {
        [Required]
        public ulong HistoryId { get; set; }
        public int? Status { get; set; } = (int)AppEnums.NormalStatus.Active;

        public class ListFoodQueryHandler : IRequestHandler<ListFoodQuery, Paged<List<FoodModel>>>
        {
            private readonly IFoodRepository _foodRepository;
            private readonly IMapper _mapper;

            public ListFoodQueryHandler(IFoodRepository foodRepository, IMapper mapper)
            {
                _foodRepository = foodRepository;
                _mapper = mapper;
            }

            public async Task<Paged<List<FoodModel>>> Handle(ListFoodQuery query, CancellationToken cancellationToken)
            {
                var predicate = ListFoodPredicate.GetPredicate(_mapper.Map<ListFoodQueryFilter>(query));

                var paged = await _foodRepository.GetPagination(
                    filter: predicate,
                    orderBy: src => src.OrderByDescending(x => x.CreateDate),
                    pageNumber: query.PageNumber,
                    pageSize: query.PageSize
                );
                var foods = paged.ProjectToList<Domain.Entities.Food, FoodModel>(_mapper.ConfigurationProvider);

                return foods;
            }
        }
    }
}
