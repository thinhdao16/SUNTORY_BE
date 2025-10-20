using AutoMapper;
using CoreV2.Application.Helpers;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Auth;
using CoreV2.Domain.Models.Health;
using System.Text.Json;

namespace CoreV2.Application.Features.Auth.Profiles
{
    public class AuthProfile : Profile
    {
        public AuthProfile()
        {
            CreateMap<User, AuthenticationModel>()
                .ForMember(des => des.Code, o => o.MapFrom(src => src.Code))
                .ForMember(des => des.Gender, o => o.MapFrom(src => UtilsHelper.ParseEnum<AppEnums.Gender>(src.Gender ?? 0)))
                .ForMember(des => des.OrganizationId, o => o.MapFrom(src => src.DefaultOrganizationId))
                .ForMember(des => des.OrganizationRole, o => o.MapFrom(src => src.DefaultOrganization.OrganizationUsers
                    .Where(a => a.Status == Convert.ToInt32(AppEnums.NormalStatus.Active)
                        && a.UserId == src.Id)
                    .FirstOrDefault().Role))
                .ForMember(des => des.UserType, o => o.MapFrom(src => src.Type))
                .ForMember(des => des.DateOfBirth, o => o.MapFrom(src => src.BirthDay))
                .ForMember(des => des.Organizations, o => o.MapFrom(src => src.OrganizationUserUsers
                    .Where(a => a.Status == Convert.ToInt32(AppEnums.NormalStatus.Active) && a.UserId == src.Id)
                    .Select(a => a.Organization)))
                .ForMember(des => des.Height, o => o.MapFrom(src => src.Height))
                .ForMember(des => des.Weight, o => o.MapFrom(src => src.Weight))
                .ForMember(des => des.HealthDocuments, o => o.MapFrom(src => DeserializeHealthDocuments(src.HealthDocuments)))
                .ForMember(des => des.HealthConditions, o => o.MapFrom(src => src.UserHealthConditionUsers
                    .Where(uhc => uhc.DeleteDate == null)
                    .Select(uhc => uhc.HealthCondition)))
                .ForMember(des => des.Lifestyles, o => o.MapFrom(src => src.UserLifestyleUsers
                    .Where(ul => ul.DeleteDate == null)
                    .Select(ul => ul.Lifestyle)))
                .ForMember(des => des.Medications, o => o.MapFrom(src => src.UserMedicationUsers
                    .Where(um => um.DeleteDate == null)))
                .ForMember(des => des.Allergies, o => o.MapFrom(src => src.AllergyUserUsers
                    .Where(au => au.DeleteDate == null)))
                .ReverseMap();

            CreateMap<RefreshToken, RefreshTokenModel>().ReverseMap();

            CreateMap<UserOtp, AcceptOTPModel>()
                .ForMember(des => des.Type, o => o.MapFrom(src => UtilsHelper.ParseEnum<AppEnums.HashCodeType>(src.Type)))
                .ReverseMap();

            // UserMedication mappings
            CreateMap<UserMedication, UserMedicationModel>()
                .ReverseMap();

            CreateMap<MedicationFrequency, MedicationFrequencyModel>()
                .ReverseMap();

            CreateMap<MedicationTime, MedicationTimeModel>()
                .ReverseMap();

            // AllergyUser mappings
            CreateMap<AllergyUser, UserAllergyModel>()
                .ReverseMap();
        }

        private static List<string>? DeserializeHealthDocuments(string? jsonString)
        {
            if (string.IsNullOrEmpty(jsonString))
                return null;

            try
            {
                return JsonSerializer.Deserialize<List<string>>(jsonString);
            }
            catch
            {
                return null;
            }
        }

        private static object? DeserializeJsonString(string? jsonString)
        {
            if (string.IsNullOrEmpty(jsonString))
                return null;

            try
            {
                return JsonSerializer.Deserialize<object>(jsonString);
            }
            catch
            {
                return jsonString; // Return original string if deserialization fails
            }
        }
    }
}

