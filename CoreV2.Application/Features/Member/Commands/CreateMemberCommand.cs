using AutoMapper;
using CoreV2.Application.Features.Account.Queries;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Member;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Member.Commands
{
    public class CreateMemberCommand : BaseFields, IRequest<MemberModel>
    {
        [Required(ErrorMessage = "Please enter the first name")]
        public required string FirstName { get; set; }

        [Required(ErrorMessage = "Please enter the last name")]
        public required string LastName { get; set; }

        [Required(ErrorMessage = "Please enter the email")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address")]
        public required string Email { get; set; }

        public string? Phone { get; set; }
        public DateTime? BirthDay { get; set; }
        public int? Gender { get; set; }
        public int Status { get; set; }
        public ulong? OrganizationId { get; set; }

        public class CreateMemberCommandHandler : IRequestHandler<CreateMemberCommand, MemberModel>
        {
            private readonly IUserRepository _userRepository;
            private readonly IMediator _mediator;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;

            public CreateMemberCommandHandler(
                IUserRepository userRepository,
                IMediator mediator,
                IUnitOfWork unitOfWork,
                IMapper mapper
            )
            {
                _userRepository = userRepository;
                _mediator = mediator;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
            }

            public async Task<MemberModel> Handle(CreateMemberCommand command, CancellationToken cancellationToken)
            {
                var dateNow = UtilsHelper.DateNow();
                await _mediator.Send(new CheckExistEmailUserQuery { Email = command.Email }, cancellationToken);

                var user = new User
                {
                    Code = UtilsHelper.RandomString(30, lowerCase: true, withTimeStamp: true),
                    Firstname = command.FirstName.Trim(),
                    Lastname = command.LastName.Trim(),
                    Email = command.Email.Trim(),
                    Phone = command.Phone?.Trim(),
                    BirthDay = command.BirthDay,
                    Gender = command.Gender,
                    PasswordSalt = "",
                    PasswordHash = "",
                    Type = Convert.ToInt32(AppEnums.UserType.Member),
                    CreateDate = dateNow,
                    Status = command.Status
                };

                user.OrganizationUserUsers = new List<OrganizationUser>
                {
                    new OrganizationUser
                    {
                        OrganizationId = command.OrganizationId,
                        UserId = user.Id,
                        Role = Convert.ToInt32(AppEnums.OrganizationUserRole.Member),
                        Status = Convert.ToInt32(AppEnums.UserStatus.Active),
                        CreateUser = command.UserId,
                        CreateDate = dateNow
                    }
                };

                //var folder = await _folderRepository.Get(e => e.OrganizationId == command.OrganizationId).ToListAsync();
                //user.FolderCreateUserNavigations = folder;

                user.DefaultOrganizationId = command.OrganizationId;

                _userRepository.Add(user);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                user.CreateUser = command.UserId;

                _userRepository.Update(user);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return _mapper.Map<MemberModel>(user);
            }
        }
    }
}
