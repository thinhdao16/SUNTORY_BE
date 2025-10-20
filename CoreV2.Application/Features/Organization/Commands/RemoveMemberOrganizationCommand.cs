using AutoMapper;
using CoreV2.Application.Features.Organization.Predicates;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Filters.Organization;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Validations.Common;
using MediatR;
using Microsoft.AspNetCore.Http;

namespace CoreV2.Application.Features.Organization.Commands
{
    public class RemoveMemberOrganizationCommand : BaseFields, IRequest<ulong>
    {
        [RequireIdValidation(ErrorMessage = "Please select a member")]
        public required ulong MemberId { get; set; }

        [RequireIdValidation(ErrorMessage = "Please select a organization")]
        public required ulong FilterOrganizationId { get; set; }

        public class RemoveMemberOrganizationCommandHandler : IRequestHandler<RemoveMemberOrganizationCommand, ulong>
        {
            private readonly IOrganizationUserRepository _organizationUserRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;

            public RemoveMemberOrganizationCommandHandler(IOrganizationUserRepository organizationUserRepository,
                IUnitOfWork unitOfWork,
                IMapper mapper)
            {
                _organizationUserRepository = organizationUserRepository;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
            }

            public async Task<ulong> Handle(RemoveMemberOrganizationCommand command, CancellationToken cancellationToken)
            {
                var filter = _mapper.Map<OrganizationUserQueryFilter>(command);
                var predicate = OrganizationPredicate.OrganizationUserQueryFilter(filter);

                var organizationUser = await _organizationUserRepository.GetOne(filter: predicate, cancellationToken: cancellationToken);

                if (organizationUser == null)
                {
                    throw new BadHttpRequestException("This member is not valid");
                }

                var dateNow = UtilsHelper.DateNow();

                organizationUser.Status = Convert.ToInt32(AppEnums.UserStatus.Removed);
                organizationUser.DeleteDate = dateNow;
                organizationUser.DeleteUser = command.UserId;

                _organizationUserRepository.Update(organizationUser);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return organizationUser.UserId;
            }
        }
    }
}

