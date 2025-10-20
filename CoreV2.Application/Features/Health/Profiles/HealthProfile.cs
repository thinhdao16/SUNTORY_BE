using AutoMapper;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Health;

namespace CoreV2.Application.Features.Health.Profiles
{
    public class HealthProfile : Profile
    {
        public HealthProfile()
        {
            // BloodType mappings
            CreateMap<BloodType, BloodTypeListModel>()
                .ReverseMap();

            // HealthCondition mappings
            CreateMap<HealthCondition, HealthConditionListModel>()
                .ReverseMap();

            CreateMap<HealthConditionCategory, HealthConditionCategoryModel>()
                .ReverseMap();

            // Allergy mappings
            CreateMap<Allergy, AllergyListModel>()
                .ReverseMap();

            CreateMap<AllergyCategory, AllergyCategoryModel>()
                .ReverseMap();

            // Medication mappings
            CreateMap<Medication, MedicationListModel>()
                .ReverseMap();

            CreateMap<MedicationCategory, MedicationCategoryModel>()
                .ReverseMap();

            // Lifestyle mappings
            CreateMap<Lifestyle, LifestyleListModel>()
                .ReverseMap();

            CreateMap<LifestyleCategory, LifestyleCategoryModel>()
                .ReverseMap();

            // Severity mappings
            CreateMap<Severity, SeverityListModel>()
                .ReverseMap();

            // MedicationTime mappings
            CreateMap<MedicationTime, MedicationTimeListModel>()
                .ReverseMap();

            // MedicationFrequency mappings
            CreateMap<MedicationFrequency, MedicationFrequencyListModel>()
                .ReverseMap();
        }
    }
}