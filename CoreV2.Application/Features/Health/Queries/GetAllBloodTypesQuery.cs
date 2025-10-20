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
    public class GetAllBloodTypesQuery : BaseFields, IRequest<List<BloodTypeListModel>>
    {
        public class GetAllBloodTypesQueryHandler : IRequestHandler<GetAllBloodTypesQuery, List<BloodTypeListModel>>
        {
            private readonly IBloodTypeRepository _bloodTypeRepository;
            private readonly IMapper _mapper;

            public GetAllBloodTypesQueryHandler(IBloodTypeRepository bloodTypeRepository, IMapper mapper)
            {
                _bloodTypeRepository = bloodTypeRepository;
                _mapper = mapper;
            }

            public async Task<List<BloodTypeListModel>> Handle(GetAllBloodTypesQuery query, CancellationToken cancellationToken)
            {
                var bloodTypes = await _bloodTypeRepository.Get(
                        filter: a => a.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove),
                        orderBy: a => a.OrderBy(c => c.Id))
                    .ProjectTo<BloodTypeListModel>(_mapper.ConfigurationProvider)
                    .ToListAsync(cancellationToken);

                return bloodTypes;
            }
        }
    }
}