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
    public class GetAllSeveritiesQuery : BaseFields, IRequest<List<SeverityListModel>>
    {
        public class GetAllSeveritiesQueryHandler : IRequestHandler<GetAllSeveritiesQuery, List<SeverityListModel>>
        {
            private readonly ISeverityRepository _severityRepository;
            private readonly IMapper _mapper;

            public GetAllSeveritiesQueryHandler(ISeverityRepository severityRepository, IMapper mapper)
            {
                _severityRepository = severityRepository;
                _mapper = mapper;
            }

            public async Task<List<SeverityListModel>> Handle(GetAllSeveritiesQuery query, CancellationToken cancellationToken)
            {
                var severities = await _severityRepository.Get(
                        filter: a => a.DeleteDate == null,
                        orderBy: a => a.OrderBy(c => c.Id))
                    .ProjectTo<SeverityListModel>(_mapper.ConfigurationProvider)
                    .ToListAsync(cancellationToken);

                return severities;
            }
        }
    }
}