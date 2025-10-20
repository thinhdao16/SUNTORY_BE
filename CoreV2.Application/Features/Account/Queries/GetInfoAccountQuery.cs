using AutoMapper;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Auth;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Health;
using CoreV2.Domain.Models.Device;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using CoreV2.Application.Helpers;

namespace CoreV2.Application.Features.Account.Queries
{
    public class GetInfoAccountQuery : IRequest<AuthenticationModel>
    {
        [Required]
        [JsonIgnore]
        public required ulong UserId { get; set; }

        public class GetInfoAccountQueryHandler : IRequestHandler<GetInfoAccountQuery, AuthenticationModel>
        {
            private readonly IUserRepository _userRepository;
            private readonly IMapper _mapper;
            private readonly Config _config;
            private readonly UrlHelper _urlHelper;

            public GetInfoAccountQueryHandler(IUserRepository userRepository,
                IMapper mapper,
                IOptions<Config> config,
                UrlHelper urlHelper)
            {
                _userRepository = userRepository;
                _mapper = mapper;
                _config = config.Value;
                _urlHelper = urlHelper;
            }

            public async Task<AuthenticationModel> Handle(GetInfoAccountQuery query, CancellationToken cancellationToken)
            {
                var user = await _userRepository.GetOne(filter: a =>
                        a.Id == query.UserId &&
                        a.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove),
                    includes: u => u.Include(a => a.OrganizationUserUsers).ThenInclude(c => c.Organization)
                        .Include(a => a.DeviceUsers.Where(d => d.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove)))
                        .Include(a => a.UserHealthConditionUsers.Where(uhc => uhc.DeleteDate == null))
                            .ThenInclude(uhc => uhc.HealthCondition)
                                .ThenInclude(hc => hc.HealthConditionCategory)
                        .Include(a => a.UserLifestyleUsers.Where(ul => ul.DeleteDate == null))
                            .ThenInclude(ul => ul.Lifestyle)
                                .ThenInclude(l => l.LifestyleCategory)
                        .Include(a => a.UserMedicationUsers.Where(um => um.DeleteDate == null))
                            .ThenInclude(um => um.Medication)
                                .ThenInclude(m => m.MedicationCategory)
                        .Include(a => a.UserMedicationUsers.Where(um => um.DeleteDate == null))
                            .ThenInclude(um => um.MedicationFrequency)
                        .Include(a => a.UserMedicationUsers.Where(um => um.DeleteDate == null))
                            .ThenInclude(um => um.MedicationTime)
                        .Include(a => a.AllergyUserUsers.Where(au => au.DeleteDate == null))
                            .ThenInclude(au => au.Allergy)
                                .ThenInclude(a => a.AllergyCategory)
                        .Include(a => a.AllergyUserUsers.Where(au => au.DeleteDate == null))
                            .ThenInclude(au => au.Severity),
                    cancellationToken: cancellationToken);

                if (user == null)
                    return null;

                var authentication = _mapper.Map<AuthenticationModel>(user);

                if (authentication != null)
                {
                    if (!string.IsNullOrEmpty(authentication.Avatar))
                    {
                        authentication.AvatarLink = _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, authentication.Avatar);
                    }

                    if (authentication.HealthDocuments != null && authentication.HealthDocuments.Count > 0)
                    {
                        List<string> healthDocumentsWithBaseUrl = new List<string>();
                        foreach (var item in authentication.HealthDocuments)
                        {
                            healthDocumentsWithBaseUrl.Add(_urlHelper.BuildHealthDocumentsStorageUrl(_config.BaseUrl, item));
                        }
                        authentication.HealthDocuments = healthDocumentsWithBaseUrl;
                    }

                    if (authentication.Organizations != null && authentication.Organizations.Count > 0)
                    {
                        foreach (var item in authentication.Organizations)
                        {
                            item.LogoLink = _urlHelper.BuildOrganizationStorageUrl(_config.BaseUrl, item.Logo);
                        }
                    }

                    // Map device information
                    if (user.DeviceUsers != null && user.DeviceUsers.Count > 0)
                    {
                        authentication.Devices = user.DeviceUsers
                            .Where(d => d.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove))
                            .Select(d => new DeviceInfoModel
                            {
                                Id = d.Id,
                                DeviceId = d.DeviceId,
                                FirebaseToken = d.FirebaseToken,
                                SignalRconnectionId = d.SignalRconnectionId,
                                IsOnline = d.IsOnline,
                                LastOnlineDate = d.LastOnlineDate,
                                IsLogout = d.IsLogout,
                                LastLogoutDate = d.LastLogoutDate,
                                IsQuiet = d.IsQuiet,
                                Status = d.Status,
                                CreateDate = d.CreateDate,
                                UpdateDate = d.UpdateDate
                            })
                            .ToList();
                    }

                    // Group health conditions by category
                    if (authentication.HealthConditions != null && authentication.HealthConditions.Count > 0)
                    {
                        authentication.GroupedHealthConditions = authentication.HealthConditions
                            .Where(hc => hc.HealthConditionCategory != null)
                            .GroupBy(hc => hc.HealthConditionCategory!.Id)
                            .Select(g => new HealthConditionGroupedModel
                            {
                                Category = g.First().HealthConditionCategory!,
                                HealthConditions = g.ToList()
                            })
                            .OrderBy(g => g.Category.Name)
                            .ToList();
                    }

                    // Group lifestyles by category
                    if (authentication.Lifestyles != null && authentication.Lifestyles.Count > 0)
                    {
                        authentication.GroupedLifestyles = authentication.Lifestyles
                            .Where(l => l.LifestyleCategory != null)
                            .GroupBy(l => l.LifestyleCategory!.Id)
                            .Select(g => new LifestyleGroupedModel
                            {
                                Category = g.First().LifestyleCategory!,
                                Lifestyles = g.ToList()
                            })
                            .OrderBy(g => g.Category.Name)
                            .ToList();
                    }

                    // Group medications by category
                    if (authentication.Medications != null && authentication.Medications.Count > 0)
                    {
                        authentication.GroupedMedications = authentication.Medications
                            .Where(m => m.Medication?.MedicationCategory != null)
                            .GroupBy(m => m.Medication.MedicationCategory!.Id)
                            .Select(g => new MedicationGroupedModel
                            {
                                Category = g.First().Medication.MedicationCategory!,
                                Medications = g.Select(um => um.Medication).ToList()
                            })
                            .OrderBy(g => g.Category.Name)
                            .ToList();
                    }

                    // Group allergies by category
                    if (authentication.Allergies != null && authentication.Allergies.Count > 0)
                    {
                        authentication.GroupedAllergies = authentication.Allergies
                            .Where(a => a.Allergy?.AllergyCategory != null)
                            .GroupBy(a => a.Allergy.AllergyCategory!.Id)
                            .Select(g => new AllergyGroupedModel
                            {
                                Category = g.First().Allergy.AllergyCategory!,
                                Allergies = g.Select(ua => ua.Allergy).ToList()
                            })
                            .OrderBy(g => g.Category.Name)
                            .ToList();
                    }
                }

                return authentication;
            }
        }
    }
}

