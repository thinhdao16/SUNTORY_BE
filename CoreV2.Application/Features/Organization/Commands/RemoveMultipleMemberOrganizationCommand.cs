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
using Microsoft.EntityFrameworkCore;

namespace CoreV2.Application.Features.Organization.Commands
{
    public class RemoveMultipleMemberOrganizationCommand : BaseFields, IRequest<List<ulong>>
    {
        [RequireIdValidation(ErrorMessage = "Please select a member")]
        public required List<ulong> MemberIds { get; set; }

        [RequireIdValidation(ErrorMessage = "Please select a organization")]
        public required ulong FilterOrganizationId { get; set; }

        public class RemoveMultipleMemberOrganizationCommandHandler : IRequestHandler<RemoveMultipleMemberOrganizationCommand, List<ulong>>
        {
            private readonly IOrganizationUserRepository _organizationUserRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;

            public RemoveMultipleMemberOrganizationCommandHandler(IOrganizationUserRepository organizationUserRepository,
                IUnitOfWork unitOfWork,
                IMapper mapper)
            {
                _organizationUserRepository = organizationUserRepository;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
            }

            public async Task<List<ulong>> Handle(RemoveMultipleMemberOrganizationCommand command, CancellationToken cancellationToken)
            {
                var filter = _mapper.Map<OrganizationUserQueryFilter>(command);
                var predicate = OrganizationPredicate.OrganizationUserQueryFilter(filter);

                var members = _organizationUserRepository.Get(filter: predicate);

                if (members == null)
                {
                    throw new BadHttpRequestException("This member is not valid");
                }

                var dateNow = UtilsHelper.DateNow();

                await members.ForEachAsync(item =>
                {
                    item.Status = Convert.ToInt32(AppEnums.UserStatus.Removed);
                    item.DeleteDate = dateNow;
                    item.DeleteUser = command.UserId;
                }, cancellationToken);

                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return await members.Select(a => a.Id).ToListAsync(cancellationToken);
            }
        }
    }
}

