using AutoMapper;
using CoreV2.Application.Features.Account.Queries;
using CoreV2.Application.Features.Auth.Event;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Account;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.Extensions.Options;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Auth.Commands
{
    public class RegisterV2Command : IRequest<AccountModel>
    {
        [Required]
        public required string FirstName { get; set; }

        [Required]
        public required string LastName { get; set; }

        [Required]
        public required string Email { get; set; }

        [Required]
        public required string Password { get; set; }

        [Required]
        public required string CompanyName { get; set; }

        [Required]
        public required ulong CountryId { get; set; }

        [Required]
        public required string Address { get; set; }

        [Required]
        public required string Image { get; set; }

        [Required]
        public required string ConfirmPassword { get; set; }

        [Required]
        public required ulong PhoneCountryId { get; set; }

        public string? Phone { get; set; }
        public string? ReturnUrl { get; set; }
        public AppEnums.RegisterType Type { get; set; }

        public class RegisterCommandHandler : IRequestHandler<RegisterV2Command, AccountModel>
        {
            private readonly IUserRepository _userRepository;
            private readonly IMediator _mediator;
            private readonly IUnitOfWork _unitOfWork;
            private readonly Config _config;
            private readonly IPublisher _publisher;
            private readonly IMapper _mapper;

            public RegisterCommandHandler(IUserRepository userRepository,
                IMediator mediator,
                IUnitOfWork unitOfWork,
                IOptions<Config> config,
                IPublisher publisher,
                IMapper mapper)
            {
                _userRepository = userRepository;
                _mediator = mediator;
                _unitOfWork = unitOfWork;
                _config = config.Value;
                _publisher = publisher;
                _mapper = mapper;
            }

            public async Task<AccountModel> Handle(RegisterV2Command command, CancellationToken cancellationToken)
            {
                if (command.Password.Trim() != command.ConfirmPassword.Trim())
                {
                    throw new Exception($"The confirm password do not match");
                }

                var dateNow = UtilsHelper.DateNow();
                await _mediator.Send(new CheckExistEmailUserQuery { Email = command.Email }, cancellationToken);

                var user = new User
                {
                    Code = UtilsHelper.RandomString(30, lowerCase: true, withTimeStamp: true),
                    Firstname = command.FirstName.Trim(),
                    Lastname = command.LastName.Trim(),
                    Email = command.Email.Trim(),
                    Phone = command.Phone?.Trim(),
                    PasswordSalt = PasswordHashHelper.GenerateSalt(),
                    Type = Convert.ToInt32(AppEnums.UserType.Owner),
                    CreateDate = dateNow,
                };

                if (command.Type == AppEnums.RegisterType.Confirm)
                {
                    user.Status = Convert.ToInt32(AppEnums.UserStatus.ConfirmEmail);
                }
                else if (command.Type == AppEnums.RegisterType.OTP)
                {
                    user.Status = Convert.ToInt32(AppEnums.UserStatus.OTPEmail);
                }
                else
                {
                    user.Status = Convert.ToInt32(AppEnums.UserStatus.Active);
                }

                user.PasswordHash = PasswordHashHelper.ComputeHash(command.Password.Trim(),
                    user.PasswordSalt,
                    _config.Pepper,
                    Constants.HashIteration);

                user.OrganizationUserUsers = new List<OrganizationUser>
                {
                    new OrganizationUser
                    {
                        Organization = new Domain.Entities.Organization
                        {
                            Code = UtilsHelper.RandomString(30, lowerCase: true, withTimeStamp: true),
                            Name = command.CompanyName,
                            Email = user.Email,
                            Phone = user.Phone,
                            PhoneCountryId = command.PhoneCountryId,
                            Address = command.Address,
                            CountryId = command.CountryId,
                            Logo = command.Image,
                            Status = Convert.ToInt32(AppEnums.NormalStatus.Active),
                            CreateUser = user.CreateUser,
                            CreateDate = dateNow,
                        },
                        Role = Convert.ToInt32(AppEnums.OrganizationUserRole.Master),
                        CreateUserNavigation = user,
                        CreateDate = dateNow,
                    }
                };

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

                _userRepository.Add(user);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                user.CreateUser = user.Id;

                _userRepository.Update(user);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                if (user.Status == Convert.ToInt32(AppEnums.UserStatus.ConfirmEmail) ||
                    user.Status == Convert.ToInt32(AppEnums.UserStatus.OTPEmail))
                {
                    await _publisher.Publish(new RegisterSuccessEvent
                    {
                        UserId = user.Id,
                        Email = user.Email,
                        Firstname = user.Firstname,
                        Lastname = user.Lastname,
                        ReturnUrl = command.ReturnUrl,
                        Type = command.Type,
                    }, cancellationToken);
                }

                return _mapper.Map<AccountModel>(user);
            }
        }
    }
}

