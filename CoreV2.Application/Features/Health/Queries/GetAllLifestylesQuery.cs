using AutoMapper;
using AutoMapper.QueryableExtensions;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Health;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CoreV2.Application.Features.Health.Queries
{
    public class GetAllLifestylesQuery : BaseFields, IRequest<List<LifestyleGroupedModel>>
    {
        public class GetAllLifestylesQueryHandler : IRequestHandler<GetAllLifestylesQuery, List<LifestyleGroupedModel>>
        {
            private readonly ILifestyleRepository _lifestyleRepository;
            private readonly IMapper _mapper;

            public GetAllLifestylesQueryHandler(ILifestyleRepository lifestyleRepository, IMapper mapper)
            {
                _lifestyleRepository = lifestyleRepository;
                _mapper = mapper;
            }

            public async Task<List<LifestyleGroupedModel>> Handle(GetAllLifestylesQuery query, CancellationToken cancellationToken)
            {
                var lifestyles = await _lifestyleRepository.Get(
                        filter: a => a.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove)
                            && a.IsDefault == Convert.ToInt32(AppEnums.DefaultStatus.True),
                        orderBy: a => a.OrderBy(c => c.LifestyleCategory.Name).ThenBy(c => c.Id),
                        includes: a => a.Include(h => h.LifestyleCategory))
                    .ProjectTo<LifestyleListModel>(_mapper.ConfigurationProvider)
                    .ToListAsync(cancellationToken);

                // Group by LifestyleCategory
                var groupedLifestyles = lifestyles
                    .Where(lifestyle => lifestyle.LifestyleCategory != null)
                    .GroupBy(lifestyle => lifestyle.LifestyleCategory!.Id)
                    .Select(g => new LifestyleGroupedModel
                    {
                        Category = g.First().LifestyleCategory!,
                        Lifestyles = g.ToList()
                    })
                    .OrderBy(g => g.Category.Name)
                    .ToList();

                return groupedLifestyles;
            }
        }
    }
}