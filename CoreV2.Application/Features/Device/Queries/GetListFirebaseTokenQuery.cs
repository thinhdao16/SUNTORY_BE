using MediatR;
using CoreV2.Domain.Models.Device;
using CoreV2.Application.Repositories;
using AutoMapper;
using CoreV2.Domain.Filters.Device;
using CoreV2.Application.Features.Device.Predicates;
using AutoMapper.QueryableExtensions;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using CoreV2.Domain.Constants;

namespace CoreV2.Application.Features.Device.Queries
{
    public class GetListFirebaseTokenQuery : IRequest<List<ListFirebaseTokenModel>>
    {
        [Required]
        public ulong UserId { get; set; }
        public int? Status { get; set; } = (int)AppEnums.NormalStatus.Active;
        
        public class GetListFirebaseTokenQueryHandler : IRequestHandler<GetListFirebaseTokenQuery, List<ListFirebaseTokenModel>>
        {
            private readonly IDeviceRepository _deviceRepository;
            private readonly IMapper _mapper;

            public GetListFirebaseTokenQueryHandler(IDeviceRepository deviceRepository, IMapper mapper)
            {
                _deviceRepository = deviceRepository;
                _mapper = mapper;
            }

            public async Task<List<ListFirebaseTokenModel>> Handle(GetListFirebaseTokenQuery query, CancellationToken cancellationToken)
            {
                var predicate = DevicePredicate.BaseQueryFilter(_mapper.Map<FirebaseTokenQueryFilter>(query));

                var tokens = await _deviceRepository.Get(filter: predicate, orderBy: a => a.OrderBy(c => c.Status).OrderBy(c => c.CreateDate))
                    .ProjectTo<ListFirebaseTokenModel>(_mapper.ConfigurationProvider)
                    .ToListAsync();

                return tokens;
            }
        }
    }
}
