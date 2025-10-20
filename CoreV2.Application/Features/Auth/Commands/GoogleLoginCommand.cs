using CoreV2.Application.Features.Auth.Event;
using CoreV2.Application.Features.Auth.Queries;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Auth;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace CoreV2.Application.Features.Auth.Commands
{
    public class GoogleLoginCommand : IRequest<AuthenticationModel>
    {
        [Required]
        public required string Token { get; set; }

        public string? ProviderId { get; set; }

        [Newtonsoft.Json.JsonIgnore]
        public string? IPAddress { get; set; }

        public class GoogleLoginCommandHandler : IRequestHandler<GoogleLoginCommand, AuthenticationModel>
        {
            private readonly IUserRepository _userRepository;
            private readonly IMediator _mediator;
            private readonly IPublisher _publisher;
            private readonly IUnitOfWork _unitOfWork;
            private readonly Config _config;
            private readonly HttpClient _httpClient;
            private readonly UrlHelper _urlHelper;

            public GoogleLoginCommandHandler(
                IUserRepository userRepository,
                IMediator mediator,
                IPublisher publisher,
                IUnitOfWork unitOfWork,
                IOptions<Config> config,
                HttpClient httpClient,
                UrlHelper urlHelper)
            {
                _userRepository = userRepository;
                _mediator = mediator;
                _publisher = publisher;
                _unitOfWork = unitOfWork;
                _config = config.Value;
                _httpClient = httpClient;
                _urlHelper = urlHelper;
            }

            public async Task<AuthenticationModel> Handle(GoogleLoginCommand command, CancellationToken cancellationToken)
            {
                try
                {
                    // Verify Google token with Google API
                    var googleUserInfo = await VerifyGoogleTokenAsync(command.Token);
                    
                    if (googleUserInfo == null || string.IsNullOrEmpty(googleUserInfo.Email))
                    {
                        throw new BadHttpRequestException("Invalid Google token or unable to retrieve user information.");
                    }

                    var email = googleUserInfo.Email.ToLower().Trim();
                    
                    // Check if user already exists
                    var user = await _userRepository.GetOne(
                        filter: a => a.Email.Equals(email),
                        includes: u => u.Include(a => a.OrganizationUserUsers).ThenInclude(c => c.Organization)
                    );

                    if (user == null)
                    {
                        // Create new user from Google info
                        user = await CreateUserFromGoogleInfo(googleUserInfo, cancellationToken);
                    }
                    else
                    {
                        // Update user status if needed
                        if (user.Status != Convert.ToInt32(AppEnums.UserStatus.Active))
                        {
                            user.Status = Convert.ToInt32(AppEnums.UserStatus.Active);
                            user.UpdateDate = DateTime.UtcNow;
                            user.UpdateUser = user.Id;
                            
                            _userRepository.Update(user);
                            await _unitOfWork.SaveChangesAsync(cancellationToken);
                        }
                    }

                    // Generate authentication
                    var authentication = await _mediator.Send(new GenerateAuthenticationQuery
                    {
                        User = user,
                    }, cancellationToken);

                    if (!string.IsNullOrEmpty(authentication.Avatar))
                    {
                        authentication.AvatarLink = _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, authentication.Avatar);
                    }

                    if (authentication.Organizations != null && authentication.Organizations.Count > 0)
                    {
                        foreach (var item in authentication.Organizations)
                        {
                            item.LogoLink = _urlHelper.BuildOrganizationStorageUrl(_config.BaseUrl, item.Logo);
                        }
                    }

                    await _publisher.Publish(new LoginSuccessEvent
                    {
                        Token = authentication.Token,
                        RefreshToken = authentication.RefreshToken,
                        IPAddress = command.IPAddress,
                        UserId = user.Id,
                    }, cancellationToken);

                    return authentication;
                }
                catch (Exception ex)
                {
                    throw new BadHttpRequestException($"Google login failed: {ex.Message}");
                }
            }

            private async Task<GoogleUserInfo?> VerifyGoogleTokenAsync(string token)
            {
                try
                {
                    var response = await _httpClient.GetAsync($"https://www.googleapis.com/oauth2/v3/tokeninfo?id_token={token}");
                    
                    if (!response.IsSuccessStatusCode)
                    {
                        return null;
                    }

                    var jsonContent = await response.Content.ReadAsStringAsync();
                    var userInfo = JsonConvert.DeserializeObject<GoogleUserInfo>(jsonContent);
                    
                    return userInfo;
                }
                catch
                {
                    return null;
                }
            }

            private async Task<User> CreateUserFromGoogleInfo(GoogleUserInfo googleInfo, CancellationToken cancellationToken)
            {
                var dateNow = UtilsHelper.DateNow();
                
                var user = new User
                {
                    Code = UtilsHelper.RandomString(30, lowerCase: true, withTimeStamp: true),
                    Firstname = (googleInfo.GivenName ?? googleInfo.Name?.Split(' ').FirstOrDefault() ?? "User").Trim(),
                    Lastname = (googleInfo.FamilyName ?? googleInfo.Name?.Split(' ').LastOrDefault() ?? "").Trim(),
                    Email = googleInfo.Email.ToLower().Trim(),
                    Phone = "",
                    PasswordSalt = PasswordHashHelper.GenerateSalt(),
                    Status = Convert.ToInt32(AppEnums.UserStatus.Active),
                    Type = Convert.ToInt32(AppEnums.UserType.Owner),
                    CreateDate = dateNow,
                    PasswordHash = "", // No password for Google users
                };

                // First: Create user without Organization
                _userRepository.Add(user);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                // Second: Update user.CreateUser and create Organization + Folder
                user.CreateUser = user.Id;

                // Tạo organization cơ bản (tương tự như RegisterSimpleCommand)
                user.OrganizationUserUsers = new List<OrganizationUser>
                {
                    new OrganizationUser
                    {
                        Organization = new Domain.Entities.Organization
                        {
                            Code = UtilsHelper.RandomString(30, lowerCase: true, withTimeStamp: true),
                            Name = $"{user.Firstname} {user.Lastname}",
                            Email = user.Email,
                            Phone = "",
                            PhoneCountryId = 1,
                            Address = "",
                            CountryId = 1,
                            Logo = "",
                            Status = Convert.ToInt32(AppEnums.NormalStatus.Active),
                            CreateUser = user.Id,
                            CreateDate = dateNow,
                        },
                        Role = Convert.ToInt32(AppEnums.OrganizationUserRole.Master),
                        CreateUserNavigation = user,
                        CreateDate = dateNow,
                    }
                };

                // Tạo folder mặc định (tương tự như RegisterSimpleCommand)
                user.FolderCreateUserNavigations = new List<Domain.Entities.Folder>
                {
                    new Domain.Entities.Folder
                    {
                        Code = UtilsHelper.RandomString(30, withTimeStamp: true),
                        Name = "Default",
                        IsDefault = 1,
                        Organization = user.OrganizationUserUsers.FirstOrDefault().Organization,
                        Status = Convert.ToInt32(AppEnums.NormalStatus.Active),
                        CreateUserNavigation = user,
                        CreateDate = dateNow,
                    }
                };

                user.DefaultOrganization = user.OrganizationUserUsers.FirstOrDefault().Organization;

                _userRepository.Update(user);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return user;
            }
        }
    }

    public class GoogleUserInfo
    {
        [JsonProperty("sub")]
        public string? Sub { get; set; }
        
        [JsonProperty("email")]
        public string Email { get; set; } = string.Empty;
        
        [JsonProperty("email_verified")]
        public bool EmailVerified { get; set; }
        
        [JsonProperty("name")]
        public string? Name { get; set; }
        
        [JsonProperty("picture")]
        public string? Picture { get; set; }
        
        [JsonProperty("given_name")]
        public string? GivenName { get; set; }
        
        [JsonProperty("family_name")]
        public string? FamilyName { get; set; }
        
        [JsonProperty("locale")]
        public string? Locale { get; set; }
    }
} 