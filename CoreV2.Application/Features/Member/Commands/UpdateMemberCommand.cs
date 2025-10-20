using AutoMapper;
using CoreV2.Application.Features.Account.Queries;
using CoreV2.Application.Features.Member.Predicates;
using CoreV2.Application.Features.Organization.Predicates;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Filters.Member;
using CoreV2.Domain.Filters.Organization;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Member;
using CoreV2.Domain.Validations.Common;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Member.Commands
{
    public class UpdateMemberCommand : BaseFields, IRequest<MemberModel>
    {
        [RequireIdValidation(ErrorMessage = "Please select a member")]
        public required ulong Id { get; set; }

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

        public List<OrganizationUser> OrganizationUsers { get; set; }

        public class UpdateMemberCommandHandler : IRequestHandler<UpdateMemberCommand, MemberModel>
        {
            private readonly IUserRepository _userRepository;
            private readonly IOrganizationUserRepository _organizationUserRepository;
            private readonly IMediator _mediator;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;

            public UpdateMemberCommandHandler(
                IUserRepository userRepository,
                IOrganizationUserRepository organizationUserRepository,
                IMediator mediator,
                IUnitOfWork unitOfWork,
                IMapper mapper
            )
            {
                _userRepository = userRepository;
                _organizationUserRepository = organizationUserRepository;
                _mediator = mediator;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
            }

            public async Task<MemberModel> Handle(UpdateMemberCommand command, CancellationToken cancellationToken)
            {
                var dateNow = UtilsHelper.DateNow();
                var predicate = MemberPredicate.BaseCommandFilter(_mapper.Map<MemberCommandFilter>(command));
                var member = await _userRepository.GetOne(filter: predicate);

                if (member == null)
                {
                    throw new BadHttpRequestException("This member is not valid");
                }

                if (member.Email != command.Email)
                {
                    await _mediator.Send(new CheckExistEmailUserQuery { Email = command.Email }, cancellationToken);
                }

                member.Firstname = command.FirstName.Trim();
                member.Lastname = command.LastName.Trim();
                member.Email = command.Email.Trim();
                member.Phone = command.Phone?.Trim();
                member.BirthDay = command.BirthDay;
                member.Gender = command.Gender;
                member.UpdateUser = command.UserId;
                member.Status = command.Status;
                member.UpdateDate = dateNow;

                var predicateOrganizationUser = OrganizationPredicate.OrganizationUserQueryFilter(new OrganizationUserQueryFilter
                {
                    UserType = command.UserType,
                    MemberId = member.Id,
                });

                member.OrganizationUserUsers = await _organizationUserRepository.Get(predicateOrganizationUser).ToListAsync();

                if (member.OrganizationUserUsers != null && member.OrganizationUserUsers.Count > 0)
                {
                    foreach (var item in member.OrganizationUserUsers)
                    {
                        item.Status = Convert.ToInt32(AppEnums.NormalStatus.Remove);
                        item.DeleteDate = member.UpdateDate;
                        item.DeleteUser = member.UpdateUser;
                    }
                }

                if (command.OrganizationUsers != null && command.OrganizationUsers.Count > 0)
                {
                    member.OrganizationUserUsers ??= new List<OrganizationUser>();

                    foreach (var organizationUser in command.OrganizationUsers)
                    {

                        var oldVersion = member.OrganizationUserUsers.Where(a => a.Status == Convert.ToInt32(AppEnums.NormalStatus.Remove) &&
                                a.OrganizationId == organizationUser.OrganizationId && a.DeleteDate == member.UpdateDate)
                            .FirstOrDefault();

                        member.OrganizationUserUsers.Add(new OrganizationUser
                        {
                            OrganizationId = organizationUser.OrganizationId,
                            Role = organizationUser.Role,
                            Status = Convert.ToInt32(AppEnums.NormalStatus.Active),
                            CreateDate = oldVersion != null ? oldVersion.CreateDate : member.UpdateDate,
                            CreateUser = oldVersion != null ? oldVersion.CreateUser : member.UpdateUser,
                            UpdateDate = member.UpdateDate,
                            UpdateUser = member.UpdateUser,
                        });
                    }
                }



                _userRepository.Update(member);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return _mapper.Map<MemberModel>(member);
            }
        }
    }
}
