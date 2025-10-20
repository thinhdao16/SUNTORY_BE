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
    public class GetAllMedicationTimesQuery : BaseFields, IRequest<List<MedicationTimeListModel>>
    {
        public class GetAllMedicationTimesQueryHandler : IRequestHandler<GetAllMedicationTimesQuery, List<MedicationTimeListModel>>
        {
            private readonly IMedicationTimeRepository _medicationTimeRepository;
            private readonly IMapper _mapper;

            public GetAllMedicationTimesQueryHandler(IMedicationTimeRepository medicationTimeRepository, IMapper mapper)
            {
                _medicationTimeRepository = medicationTimeRepository;
                _mapper = mapper;
            }

            public async Task<List<MedicationTimeListModel>> Handle(GetAllMedicationTimesQuery query, CancellationToken cancellationToken)
            {
                var medicationTimes = await _medicationTimeRepository.Get(
                        filter: a => a.DeleteDate == null,
                        orderBy: a => a.OrderBy(c => c.Id))
                    .ProjectTo<MedicationTimeListModel>(_mapper.ConfigurationProvider)
                    .ToListAsync(cancellationToken);

                return medicationTimes;
            }
        }
    }
}