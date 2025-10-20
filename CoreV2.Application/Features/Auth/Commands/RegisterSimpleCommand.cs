using AutoMapper;
using CoreV2.Application.Features.Account.Queries;
using CoreV2.Application.Features.Auth.Event;
using CoreV2.Application.Features.Device.Commands;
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
    public class RegisterSimpleCommand : IRequest<AccountModel>
    {
        [Required(ErrorMessage = "Firstname is required")]
        public required string FirstName { get; set; }

        [Required(ErrorMessage = "Lastname is required")]
        public required string LastName { get; set; }

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email format")]
        public required string Email { get; set; }

        [Required(ErrorMessage = "Password is required")]
        public required string Password { get; set; }

        public string? ReturnUrl { get; set; }

        public string? DeviceId { get; set; }

        public string? FirebaseToken { get; set; }

        public class RegisterSimpleCommandHandler : IRequestHandler<RegisterSimpleCommand, AccountModel>
        {
            private readonly IUserRepository _userRepository;
            private readonly IMediator _mediator;
            private readonly IUnitOfWork _unitOfWork;
            private readonly Config _config;
            private readonly IPublisher _publisher;
            private readonly IMapper _mapper;

            public RegisterSimpleCommandHandler(IUserRepository userRepository,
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

            public async Task<AccountModel> Handle(RegisterSimpleCommand command, CancellationToken cancellationToken)
            {
                var dateNow = UtilsHelper.DateNow();

                // Kiểm tra email đã tồn tại
                await _mediator.Send(new CheckExistEmailUserQuery { Email = command.Email }, cancellationToken);

                var user = new User
                {
                    Code = UtilsHelper.RandomString(30, lowerCase: true, withTimeStamp: true),
                    Firstname = command.FirstName.Trim(),
                    Lastname = command.LastName.Trim(),
                    Email = command.Email.Trim(),
                    Phone = "",
                    PasswordSalt = PasswordHashHelper.GenerateSalt(),
                    Type = Convert.ToInt32(AppEnums.UserType.Owner),
                    CreateDate = dateNow,
                };

                user.PasswordHash = PasswordHashHelper.ComputeHash(command.Password.Trim(),
                    user.PasswordSalt,
                    _config.Pepper,
                    Constants.HashIteration);

                user.Status = Convert.ToInt32(AppEnums.UserStatus.OTPEmail);

                // Tạo organization cơ bản (sẽ được cập nhật đầy đủ sau)
                user.OrganizationUserUsers = new List<OrganizationUser>
                {
                    new OrganizationUser
                    {
                        Organization = new Domain.Entities.Organization
                        {
                            Code = UtilsHelper.RandomString(30, lowerCase: true, withTimeStamp: true),
                            Name = $"{command.FirstName} {command.LastName}",
                            Email = user.Email,
                            Phone = "",
                            PhoneCountryId = 1,
                            Address = "",
                            CountryId = 1,
                            Status = Convert.ToInt32(AppEnums.NormalStatus.Active),
                            CreateUser = user.CreateUser,
                            CreateDate = dateNow,
                        },
                        Role = Convert.ToInt32(AppEnums.OrganizationUserRole.Master),
                        CreateUserNavigation = user,
                        CreateDate = dateNow,
                    }
                };

                // Tạo folder mặc định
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

                // Tạo hoặc cập nhật device nếu có DeviceId
                if (!string.IsNullOrEmpty(command.DeviceId))
                {
                    await _mediator.Send(new CreateDeviceCommand
                    {
                        UserId = user.Id,
                        DeviceId = command.DeviceId,
                        FirebaseToken = command.FirebaseToken
                    }, cancellationToken);
                }

                // Gửi email xác thực hoặc hoàn thành đăng ký
                if (user.Status == Convert.ToInt32(AppEnums.UserStatus.OTPEmail))
                {
                    await _publisher.Publish(new RegisterSuccessEvent
                    {
                        UserId = user.Id,
                        Email = user.Email,
                        Firstname = user.Firstname,
                        Lastname = user.Lastname,
                        ReturnUrl = command.ReturnUrl,
                        Type = AppEnums.RegisterType.OTP,
                    }, cancellationToken);
                }

                return _mapper.Map<AccountModel>(user);
            }
        }
    }
}

