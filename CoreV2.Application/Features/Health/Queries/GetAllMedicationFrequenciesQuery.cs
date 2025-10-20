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
    public class GetAllMedicationFrequenciesQuery : BaseFields, IRequest<List<MedicationFrequencyListModel>>
    {
        public class GetAllMedicationFrequenciesQueryHandler : IRequestHandler<GetAllMedicationFrequenciesQuery, List<MedicationFrequencyListModel>>
        {
            private readonly IMedicationFrequencyRepository _medicationFrequencyRepository;
            private readonly IMapper _mapper;

            public GetAllMedicationFrequenciesQueryHandler(IMedicationFrequencyRepository medicationFrequencyRepository, IMapper mapper)
            {
                _medicationFrequencyRepository = medicationFrequencyRepository;
                _mapper = mapper;
            }

            public async Task<List<MedicationFrequencyListModel>> Handle(GetAllMedicationFrequenciesQuery query, CancellationToken cancellationToken)
            {
                var medicationFrequencies = await _medicationFrequencyRepository.Get(
                        filter: a => a.DeleteDate == null,
                        orderBy: a => a.OrderBy(c => c.Id))
                    .ProjectTo<MedicationFrequencyListModel>(_mapper.ConfigurationProvider)
                    .ToListAsync(cancellationToken);

                return medicationFrequencies;
            }
        }
    }
}