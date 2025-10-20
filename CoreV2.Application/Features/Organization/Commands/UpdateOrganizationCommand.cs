using AutoMapper;
using CoreV2.Application.Features.Organization.Extensions;
using CoreV2.Application.Features.Organization.Predicates;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Filters.Organization;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Organization;
using CoreV2.Domain.Validations.Common;
using MediatR;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace CoreV2.Application.Features.Organization.Commands
{
    public class UpdateOrganizationCommand : BaseFields, IRequest<OrganizationModel>
    {
        [RequireIdValidation(ErrorMessage = "Please select a organization")]
        public required ulong Id { get; set; }

        [Required(ErrorMessage = "Please enter the organization code")]
        public required string Code { get; set; }

        [Required(ErrorMessage = "Please enter the organization name")]
        public string Name { get; set; } = null!;

        public string? Address { get; set; }
        public string? Phone { get; set; }
        public ulong PhoneCountryId { get; set; }
        public string? Description { get; set; }
        public ulong CountryId { get; set; }
        public string? Logo { get; set; }
        public IFormFile? FileLogo { get; set; }
        public List<OrganizationUser>? OrganizationUsers { get; set; }
        public string? JsonOrganizationUsers { get; set; }

        [JsonIgnore]
        public AppEnums.OrganizationTypeUpdate TypeUpdate { get; set; } = AppEnums.OrganizationTypeUpdate.All;

        public class UpdateOrganizationCommandHandler : IRequestHandler<UpdateOrganizationCommand, OrganizationModel>
        {
            private readonly IOrganizationRepository _organizationRepository;
            private readonly IOrganizationUserRepository _organizationUserRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;
            private readonly IWebHostEnvironment _env;
            private readonly string _webRoot;
            private readonly string _pathLogo;
            private readonly string _prefix;

            public UpdateOrganizationCommandHandler(IOrganizationRepository organizationRepository,
                IOrganizationUserRepository organizationUserRepository,
                IUnitOfWork unitOfWork,
                IMapper mapper,
                IWebHostEnvironment env)
            {
                _organizationRepository = organizationRepository;
                _organizationUserRepository = organizationUserRepository;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
                _env = env;
                _webRoot = _env.WebRootPath;
                _prefix = "Logo";
                _pathLogo = Path.Combine(_webRoot, "ht", "data", "image", "organization");
            }

            public async Task<OrganizationModel> Handle(UpdateOrganizationCommand command, CancellationToken cancellationToken)
            {
                var filter = _mapper.Map<OrganizationCommandFilter>(command);
                var predicate = OrganizationPredicate.BaseCommandFilter(filter);
                var organization = await _organizationRepository.GetOne(filter: predicate, cancellationToken: cancellationToken);

                if (organization == null)
                {
                    throw new BadHttpRequestException("This organization is not valid");
                }

                var dateNow = UtilsHelper.DateNow();


                organization.Name = command.Name.Trim();
                organization.Address = command.Address?.Trim();
                organization.Phone = command.Phone?.Trim();
                organization.PhoneCountryId = command.CountryId;
                organization.Description = command.Description?.Trim();
                organization.CountryId = command.CountryId;
                organization.Logo = await OrganizationExtension.SaveLogo(_pathLogo, _prefix, command.FileLogo, cancellationToken);
                organization.UpdateDate = dateNow;
                organization.UpdateUser = command.UserId;

                if (command.TypeUpdate == AppEnums.OrganizationTypeUpdate.All)
                {
                    var predicateOrganizationUser = OrganizationPredicate.OrganizationUserQueryFilter(new OrganizationUserQueryFilter
                    {
                        UserType = command.UserType,
                        FilterOrganizationId = organization.Id,
                    });

                    organization.OrganizationUsers = await _organizationUserRepository.Get(predicateOrganizationUser).ToListAsync(cancellationToken: cancellationToken);

                    if (organization.OrganizationUsers != null && organization.OrganizationUsers.Count > 0)
                    {
                        foreach (var item in organization.OrganizationUsers)
                        {
                            item.Status = Convert.ToInt32(AppEnums.NormalStatus.Remove);
                            item.DeleteDate = organization.UpdateDate;
                            item.DeleteUser = organization.UpdateUser;
                        }
                    }

                    if (command.OrganizationUsers != null && command.OrganizationUsers.Count > 0)
                    {
                        organization.OrganizationUsers ??= new List<OrganizationUser>();

                        foreach (var organizationUser in command.OrganizationUsers)
                        {
                            var oldVersion = organization.OrganizationUsers.Where(a => a.Status == Convert.ToInt32(AppEnums.NormalStatus.Remove) &&
                                    a.OrganizationId == organizationUser.OrganizationId && a.DeleteDate == organization.UpdateDate)
                                .FirstOrDefault();

                            organization.OrganizationUsers.Add(new OrganizationUser
                            {
                                UserId = organizationUser.UserId,
                                Role = organizationUser.Role,
                                Status = Convert.ToInt32(AppEnums.NormalStatus.Active),
                                CreateDate = oldVersion != null ? oldVersion.CreateDate : organization.UpdateDate,
                                CreateUser = oldVersion != null ? oldVersion.CreateUser : organization.UpdateUser,
                                UpdateDate = organization.UpdateDate,
                                UpdateUser = organization.UpdateUser,
                            });
                        }
                    }
                }

                _organizationRepository.Update(organization);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return _mapper.Map<OrganizationModel>(organization);
            }
        }
    }
}

