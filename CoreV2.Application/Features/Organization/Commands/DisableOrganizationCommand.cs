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
    public class DisableOrganizationCommand : BaseFields, IRequest<ulong>
    {
        [RequireIdValidation(ErrorMessage = "Please select a organization")]
        public required ulong Id { get; set; }

        public class DisableOrganizationCommandHandler : IRequestHandler<DisableOrganizationCommand, ulong>
        {
            private readonly IOrganizationRepository _organizationRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;

            public DisableOrganizationCommandHandler(IOrganizationRepository organizationRepository,
                IUnitOfWork unitOfWork,
                IMapper mapper)
            {
                _organizationRepository = organizationRepository;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
            }

            public async Task<ulong> Handle(DisableOrganizationCommand command, CancellationToken cancellationToken)
            {
                var filter = _mapper.Map<OrganizationCommandFilter>(command);
                var predicate = OrganizationPredicate.BaseCommandFilter(filter);
                var organization = await _organizationRepository.GetOne(filter: predicate, cancellationToken: cancellationToken);

                if (organization == null)
                {
                    throw new BadHttpRequestException("This organization is not valid");
                }

                var dateNow = UtilsHelper.DateNow();

                organization.Status = Convert.ToInt32(AppEnums.NormalStatus.InActive);
                organization.UpdateDate = dateNow;
                organization.UpdateUser = command.UserId;

                _organizationRepository.Update(organization);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return organization.Id;
            }
        }
    }
}

