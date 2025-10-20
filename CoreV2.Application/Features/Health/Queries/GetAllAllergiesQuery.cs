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
    public class GetAllAllergiesQuery : BaseFields, IRequest<List<AllergyGroupedModel>>
    {
        public class GetAllAllergiesQueryHandler : IRequestHandler<GetAllAllergiesQuery, List<AllergyGroupedModel>>
        {
            private readonly IAllergyRepository _allergyRepository;
            private readonly IMapper _mapper;

            public GetAllAllergiesQueryHandler(IAllergyRepository allergyRepository, IMapper mapper)
            {
                _allergyRepository = allergyRepository;
                _mapper = mapper;
            }

            public async Task<List<AllergyGroupedModel>> Handle(GetAllAllergiesQuery query, CancellationToken cancellationToken)
            {
                var allergies = await _allergyRepository.Get(
                        filter: a => a.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove)
                            && a.IsDefault == Convert.ToInt32(AppEnums.DefaultStatus.True),
                        orderBy: a => a.OrderBy(c => c.AllergyCategory.Name).ThenBy(c => c.Id),
                        includes: a => a.Include(h => h.AllergyCategory))
                    .ProjectTo<AllergyListModel>(_mapper.ConfigurationProvider)
                    .ToListAsync(cancellationToken);

                // Group by AllergyCategory
                var groupedAllergies = allergies
                    .Where(allergy => allergy.AllergyCategory != null)
                    .GroupBy(allergy => allergy.AllergyCategory!.Id)
                    .Select(g => new AllergyGroupedModel
                    {
                        Category = g.First().AllergyCategory!,
                        Allergies = g.ToList()
                    })
                    .OrderBy(g => g.Category.Name)
                    .ToList();

                return groupedAllergies;
            }
        }
    }
}