using System.ComponentModel.DataAnnotations;
using MediatR;
using CoreV2.Domain.Models.S3;
using CoreV2.Application.Features.S3.Predicates;
using CoreV2.Domain.Filters.S3;
using CoreV2.Application.Repositories;
using AutoMapper;
using Swashbuckle.AspNetCore.Annotations;

namespace CoreV2.Application.Features.S3.Queries
{
    public class S3FileInfoQuery : IRequest<S3FileInfoModel>
    {
        [Required]
        [SwaggerIgnore]
        public ulong UserId { get; set; }
        [Required]
        public ulong Id { get; set; }

        public class S3FileInfoQueryHandler : IRequestHandler<S3FileInfoQuery, S3FileInfoModel>
        {
            private readonly IS3FileInfoRepository _s3FileInfoRepository;
            private readonly IMapper _mapper;

            public S3FileInfoQueryHandler(IS3FileInfoRepository s3FileInfoRepository, IMapper mapper)
            {
                _s3FileInfoRepository = s3FileInfoRepository;
                _mapper = mapper;
            }

            public async Task<S3FileInfoModel> Handle(S3FileInfoQuery query, CancellationToken cancellationToken)
            {
                var predicate = S3FileInfoPredicates.BaseQueryFilter(_mapper.Map<S3FileInfoQueryFilter>(query));
                var s3FileInfo = await _s3FileInfoRepository.GetOne<S3FileInfoModel>(
                    filter: predicate,
                    cancellationToken: cancellationToken);

                return s3FileInfo;
            }
            
        }
    }
}