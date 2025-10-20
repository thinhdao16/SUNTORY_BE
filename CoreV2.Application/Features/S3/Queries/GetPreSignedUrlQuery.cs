using System.ComponentModel.DataAnnotations;
using CoreV2.Application.Services;
using MediatR;

namespace CoreV2.Application.Features.S3.Queries
{
    public class GetPreSignedUrlQuery : IRequest<List<string>>
    {
        [Required]
        public List<string> Keys { get; set; }

        public class GetPreSignedUrlQueryHandler : IRequestHandler<GetPreSignedUrlQuery, List<string>>
        {
            private readonly IS3Service _s3Service;

            public GetPreSignedUrlQueryHandler(IS3Service s3Service)
            {
                _s3Service = s3Service;
            }

            public async Task<List<string>> Handle(GetPreSignedUrlQuery query, CancellationToken cancellationToken)
            {
                List<string> preSignUrls = new List<string>();

                foreach (var key in query.Keys)
                {
                    var preSignUrl = await _s3Service.GetPresignedUrlAsync(key, 1, cancellationToken);
                    preSignUrls.Add(preSignUrl);
                }
                return preSignUrls;
            }
        }
    }
}