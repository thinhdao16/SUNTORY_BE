using AutoMapper;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Chat;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using CoreV2.Application.Helpers;
using CoreV2.Domain.Models.Common;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Account.Queries
{
    public class GetUserBasicInfoQuery : IRequest<UserBasicInfoModel?>
    {
        [Required]
        public required ulong UserId { get; set; }
    }

    public class GetUserBasicInfoQueryHandler : IRequestHandler<GetUserBasicInfoQuery, UserBasicInfoModel?>
    {
        private readonly IUserRepository _userRepository;
        private readonly IMapper _mapper;
        private readonly ILogger<GetUserBasicInfoQueryHandler> _logger;
        private readonly Config _config;
        private readonly UrlHelper _urlHelper;

        public GetUserBasicInfoQueryHandler(
            IUserRepository userRepository,
            IMapper mapper,
            ILogger<GetUserBasicInfoQueryHandler> logger,
            IOptions<Config> config,
            UrlHelper urlHelper)
        {
            _userRepository = userRepository;
            _mapper = mapper;
            _logger = logger;
            _config = config.Value;
            _urlHelper = urlHelper;
        }

        public async Task<UserBasicInfoModel?> Handle(GetUserBasicInfoQuery query, CancellationToken cancellationToken)
        {
            try
            {
                var user = await _userRepository.GetOne(
                    filter: u => u.Id == query.UserId && u.DeleteDate == null,
                    cancellationToken: cancellationToken);

                if (user == null)
                {
                    _logger.LogWarning($"User not found for UserId: {query.UserId}");
                    return null;
                }

                return new UserBasicInfoModel
                {
                    Id = user.Id,
                    Code = user.Code ?? string.Empty,
                    Firstname = user.Firstname ?? string.Empty,
                    Lastname = user.Lastname ?? string.Empty,
                    Email = user.Email ?? string.Empty,
                    Avatar = user.Avatar != null ? _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, user.Avatar) : null
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting user basic info for UserId: {query.UserId}");
                return null;
            }
        }
    }
} 