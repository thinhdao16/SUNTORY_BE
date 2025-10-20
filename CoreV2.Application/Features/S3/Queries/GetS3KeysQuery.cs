using System.ComponentModel.DataAnnotations;
using AutoMapper;
using CoreV2.Application.Repositories;
using CoreV2.Application.Features.S3.Predicates;
using CoreV2.Domain.Filters.S3;
using CoreV2.Domain.Models.S3;
using MediatR;
using AutoMapper.QueryableExtensions;
using Microsoft.EntityFrameworkCore;

namespace CoreV2.Application.Features.S3.Queries
{
    public class GetS3KeysQuery : IRequest<List<S3KeyModel>>
    {
        [Required]
        public List<ulong> ChatMessageIds { get; set; }

        public class GetS3KeysQueryHandler : IRequestHandler<GetS3KeysQuery, List<S3KeyModel>>
        {
            private readonly IMapper _mapper;
            private readonly IS3FileInfoRepository _s3FileInfoRepository;
            
            public GetS3KeysQueryHandler(IS3FileInfoRepository s3FileInfoRepository, IMapper mapper)
            {
                _s3FileInfoRepository = s3FileInfoRepository;
                _mapper = mapper;
            }

            public async Task<List<S3KeyModel>> Handle(GetS3KeysQuery query, CancellationToken cancellationToken)
            {
                var predicate = S3KeysPredicates.BaseQueryFilter(_mapper.Map<S3KeysQueryFilter>(query));
                var s3Keys = _s3FileInfoRepository.Get(
                    filter: predicate,
                    orderBy: s => s.OrderByDescending(a => a.CreateDate))
                    .ProjectTo<S3KeyModel>(_mapper.ConfigurationProvider)
                    .ToListAsync();

                return await s3Keys;
            }
        }
    }
}