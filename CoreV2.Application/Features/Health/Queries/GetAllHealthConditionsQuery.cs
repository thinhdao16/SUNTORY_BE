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
    public class GetAllHealthConditionsQuery : BaseFields, IRequest<List<HealthConditionGroupedModel>>
    {
        public class GetAllHealthConditionsQueryHandler : IRequestHandler<GetAllHealthConditionsQuery, List<HealthConditionGroupedModel>>
        {
            private readonly IHealthConditionRepository _healthConditionRepository;
            private readonly IMapper _mapper;

            public GetAllHealthConditionsQueryHandler(IHealthConditionRepository healthConditionRepository, IMapper mapper)
            {
                _healthConditionRepository = healthConditionRepository;
                _mapper = mapper;
            }

            public async Task<List<HealthConditionGroupedModel>> Handle(GetAllHealthConditionsQuery query, CancellationToken cancellationToken)
            {
                var healthConditions = await _healthConditionRepository.Get(
                        filter: a => a.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove)
                            && a.IsDefault == Convert.ToInt32(AppEnums.DefaultStatus.True),
                        orderBy: a => a.OrderBy(c => c.HealthConditionCategory.Name).ThenBy(c => c.Id),
                        includes: a => a.Include(h => h.HealthConditionCategory))
                    .ProjectTo<HealthConditionListModel>(_mapper.ConfigurationProvider)
                    .ToListAsync(cancellationToken);

                // Group by HealthConditionCategory
                var groupedHealthConditions = healthConditions
                    .Where(hc => hc.HealthConditionCategory != null)
                    .GroupBy(hc => hc.HealthConditionCategory!.Id)
                    .Select(g => new HealthConditionGroupedModel
                    {
                        Category = g.First().HealthConditionCategory!,
                        HealthConditions = g.ToList()
                    })
                    .OrderBy(g => g.Category.Name)
                    .ToList();

                return groupedHealthConditions;
            }
        }
    }
}