using AutoMapper;
using CoreV2.Application.Features.Organization.Extensions;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Organization;
using MediatR;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Organization.Commands
{
    public class CreateOrganizationCommand : BaseFields, IRequest<OrganizationModel>
    {
        [Required(ErrorMessage = "Please enter the organization code")]
        public required string Code { get; set; }

        public required string Name { get; set; }
        public string? Address { get; set; }
        public string? Phone { get; set; }
        public ulong PhoneCountryId { get; set; }
        public string? Description { get; set; }
        public string? Logo { get; set; }
        public IFormFile? FileLogo { get; set; }

        public List<OrganizationUser>? OrganizationUsers { get; set; }
        public string? JsonOrganizationUsers { get; set; }

        public class CreateOrganizationCommandHandler : IRequestHandler<CreateOrganizationCommand, OrganizationModel>
        {
            private readonly IOrganizationRepository _organizationRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;
            private readonly IWebHostEnvironment _env;
            private readonly string _webRoot;
            private readonly string _pathLogo;
            private readonly string _prefix;

            public CreateOrganizationCommandHandler(IOrganizationRepository organizationRepository,
                IUnitOfWork unitOfWork,
                IMapper mapper,
                IWebHostEnvironment env)
            {
                _organizationRepository = organizationRepository;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
                _env = env;
                _webRoot = _env.WebRootPath;
                _prefix = "Logo";
                _pathLogo = Path.Combine(_webRoot, "ht", "data", "image", "organization");
            }

            public async Task<OrganizationModel> Handle(CreateOrganizationCommand command, CancellationToken cancellationToken)
            {
                var dateNow = UtilsHelper.DateNow();

                var organization = new Domain.Entities.Organization
                {
                    Code = command.Code.Trim(),
                    Name = command.Name.Trim(),
                    Address = command.Address?.Trim(),
                    Phone = command.Phone?.Trim(),
                    PhoneCountryId = command.PhoneCountryId,
                    Description = command.Description?.Trim(),
                    Logo = await OrganizationExtension.SaveLogo(_pathLogo, _prefix, command.FileLogo, cancellationToken),
                    Status = Convert.ToInt32(AppEnums.NormalStatus.Active),
                    CreateDate = dateNow,
                    CreateUser = command.UserId,
                };

                if (command.OrganizationUsers != null && command.OrganizationUsers.Count > 0)
                {
                    organization.OrganizationUsers ??= new List<OrganizationUser>();

                    foreach (var organizationUser in command.OrganizationUsers)
                    {
                        organization.OrganizationUsers.Add(new OrganizationUser
                        {
                            UserId = organizationUser.UserId,
                            Role = organizationUser.Role,
                            Status = Convert.ToInt32(AppEnums.NormalStatus.Active),
                            CreateDate = dateNow,
                            CreateUser = command.UserId,
                            UpdateDate = organization.UpdateDate,
                            UpdateUser = organization.UpdateUser,
                        });
                    }
                }

                _organizationRepository.Add(organization);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return _mapper.Map<OrganizationModel>(organization);
            }
        }
    }
}

