using AutoMapper;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Account.Queries
{
    public class GetUsersBasicInfoQuery : IRequest<List<UserBasicInfoModel>>
    {
        [Required]
        public required List<ulong> UserIds { get; set; }
    }

    public class GetUsersBasicInfoQueryHandler : IRequestHandler<GetUsersBasicInfoQuery, List<UserBasicInfoModel>>
    {
        private readonly IUserRepository _userRepository;
        private readonly IMapper _mapper;
        private readonly ILogger<GetUsersBasicInfoQueryHandler> _logger;
        private readonly Config _config;
        private readonly UrlHelper _urlHelper;

        public GetUsersBasicInfoQueryHandler(
            IUserRepository userRepository,
            IMapper mapper,
            ILogger<GetUsersBasicInfoQueryHandler> logger,
            IOptions<Config> config,
            UrlHelper urlHelper)
        {
            _userRepository = userRepository;
            _mapper = mapper;
            _logger = logger;
            _config = config.Value;
            _urlHelper = urlHelper;
        }

        public async Task<List<UserBasicInfoModel>> Handle(GetUsersBasicInfoQuery query, CancellationToken cancellationToken)
        {
            try
            {
                if (query.UserIds == null || !query.UserIds.Any())
                {
                    return new List<UserBasicInfoModel>();
                }

                // Lấy danh sách users từ database
                var users = await _userRepository.Get(
                    filter: u => query.UserIds.Contains(u.Id) && u.DeleteDate == null)
                    .ToListAsync(cancellationToken);

                if (users == null || !users.Any())
                {
                    _logger.LogWarning($"No users found for UserIds: {string.Join(", ", query.UserIds)}");
                    return new List<UserBasicInfoModel>();
                }

                // Map từ User entities sang UserBasicInfoModel
                var userBasicInfos = users.Select(user => new UserBasicInfoModel
                {
                    Id = user.Id,
                    Code = user.Code ?? string.Empty,
                    Firstname = user.Firstname ?? string.Empty,
                    Lastname = user.Lastname ?? string.Empty,
                    Email = user.Email ?? string.Empty,
                    Avatar = user.Avatar != null ? _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, user.Avatar) : null
                }).ToList();

                _logger.LogInformation($"Successfully retrieved {userBasicInfos.Count} users from {query.UserIds.Count} requested UserIds");

                return userBasicInfos;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting users basic info for UserIds: {string.Join(", ", query.UserIds)}");
                return new List<UserBasicInfoModel>();
            }
        }
    }
} 