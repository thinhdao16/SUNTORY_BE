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
    public class GetAllMedicationsQuery : BaseFields, IRequest<List<MedicationGroupedModel>>
    {
        public class GetAllMedicationsQueryHandler : IRequestHandler<GetAllMedicationsQuery, List<MedicationGroupedModel>>
        {
            private readonly IMedicationRepository _medicationRepository;
            private readonly IMapper _mapper;

            public GetAllMedicationsQueryHandler(IMedicationRepository medicationRepository, IMapper mapper)
            {
                _medicationRepository = medicationRepository;
                _mapper = mapper;
            }

            public async Task<List<MedicationGroupedModel>> Handle(GetAllMedicationsQuery query, CancellationToken cancellationToken)
            {
                var medications = await _medicationRepository.Get(
                        filter: a => a.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove)
                            && a.IsDefault == Convert.ToInt32(AppEnums.DefaultStatus.True),
                        orderBy: a => a.OrderBy(c => c.MedicationCategory.Name).ThenBy(c => c.Id),
                        includes: a => a.Include(h => h.MedicationCategory))
                    .ProjectTo<MedicationListModel>(_mapper.ConfigurationProvider)
                    .ToListAsync(cancellationToken);

                // Group by MedicationCategory
                var groupedMedications = medications
                    .Where(medication => medication.MedicationCategory != null)
                    .GroupBy(medication => medication.MedicationCategory!.Id)
                    .Select(g => new MedicationGroupedModel
                    {
                        Category = g.First().MedicationCategory!,
                        Medications = g.ToList()
                    })
                    .OrderBy(g => g.Category.Name)
                    .ToList();

                return groupedMedications;
            }
        }
    }
}