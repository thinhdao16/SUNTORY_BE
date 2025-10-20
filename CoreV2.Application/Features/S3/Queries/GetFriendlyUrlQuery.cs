using System.ComponentModel.DataAnnotations;
using MediatR;
using CoreV2.Application.Services;

namespace CoreV2.Application.Features.S3.Queries
{
    public class GetFriendlyUrlQuery : IRequest<List<string>>
    {
        [Required]
        public List<string> Keys { get; set; }
    }

    public class GetFriendlyUrlQueryHandler : IRequestHandler<GetFriendlyUrlQuery, List<string>>
    {
        private readonly IS3Service _s3Service;

        public GetFriendlyUrlQueryHandler(IS3Service s3Service)
        {
            _s3Service = s3Service;
        }

        public async Task<List<string>> Handle(GetFriendlyUrlQuery request, CancellationToken cancellationToken)
        {
            List<string> result = new List<string>();
            foreach (var key in request.Keys)
            {
                var url = _s3Service.GetFriendlyUrl(key, cancellationToken);
                result.Add(url);
            }
            return result;
        }
    }
}