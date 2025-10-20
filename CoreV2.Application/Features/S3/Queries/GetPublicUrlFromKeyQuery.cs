using System.ComponentModel.DataAnnotations;
using CoreV2.Application.Services;
using MediatR;

namespace CoreV2.Application.Features.S3.Queries
{
    public class GetPublicUrlFromKeyQuery : IRequest<string>
    {
        [Required]
        public string Key { get; set; }

        public class GetPublicUrlFromKeyQueryHandler : IRequestHandler<GetPublicUrlFromKeyQuery, string>
        {
            private readonly IS3Service _s3Service;

            public GetPublicUrlFromKeyQueryHandler(IS3Service s3Service)
            {
                _s3Service = s3Service;
            }

            public async Task<string> Handle(GetPublicUrlFromKeyQuery query, CancellationToken cancellationToken)
            {
                return _s3Service.GetPublicUrlAsync(query.Key);
            }
        }
    }
} 