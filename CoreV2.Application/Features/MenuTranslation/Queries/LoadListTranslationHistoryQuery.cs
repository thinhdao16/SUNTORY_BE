using CoreV2.Application.Features.MenuTranslation.Predicates;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.MenuTranslation;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using AutoMapper;
using Swashbuckle.AspNetCore.Annotations;
using System.ComponentModel.DataAnnotations;
using CoreV2.Domain.Constants;
using CoreV2.Application.Helpers;
using CoreV2.Domain.Filters.Menu;

namespace CoreV2.Application.Features.MenuTranslation.Queries
{
    public class LoadListTranslationHistoryQuery : BasePaginationQuery, IRequest<Paged<List<MenuTranslationHistoryModel>>>
    {
        [SwaggerIgnore]
        [Required]
        public ulong UserId { get; set; }

        [FromQuery(Name = "name")]
        public string? Name { get; set; }

        [FromQuery(Name = "status")]
        public int? Status { get; set; } = (int)AppEnums.NormalStatus.Active;

        public class LoadListTranslationHistoryQueryHandler : IRequestHandler<LoadListTranslationHistoryQuery, Paged<List<MenuTranslationHistoryModel>>>
        {
            private readonly IMenuTranslationRepository _menuTranslationRepository; 
            private readonly IMapper _mapper;

            public LoadListTranslationHistoryQueryHandler(IMenuTranslationRepository menuTranslationRepository, IMapper mapper)
            {
                _menuTranslationRepository = menuTranslationRepository;
                _mapper = mapper;
            }

            public async Task<Paged<List<MenuTranslationHistoryModel>>> Handle(LoadListTranslationHistoryQuery query, CancellationToken cancellationToken)
            {
                var predicate = LoadListTranslationPredicate.GetPredicate(_mapper.Map<MenuListQueryFilter>(query));
                var paged = await _menuTranslationRepository.GetPagination(
                    filter: predicate,
                    orderBy: src => src.OrderByDescending(x => x.CreateDate),
                    pageNumber: query.PageNumber,
                    pageSize: query.PageSize
                );
                var menuTranslations = paged.ProjectToList<Domain.Entities.MenuTranslationHistory, MenuTranslationHistoryModel>(_mapper.ConfigurationProvider);

                return menuTranslations;
            }
        }
    }
}