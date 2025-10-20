namespace CoreV2.Domain.Models.Chat
{
    public class HealthAnalysisSupportRequestModel
    {
        public string SessionId { get; set; } = string.Empty;
        public List<string> ImagePaths { get; set; } = new List<string>();
        public string Text { get; set; } = string.Empty;
        public string TargetLang { get; set; } = "vi";
        public PersonalInfoModel PersonalInfo { get; set; } = new PersonalInfoModel();
        public string Model { get; set; } = string.Empty;
        public string ProviderType { get; set; } = string.Empty;
        public bool EnableThinking { get; set; } = true;
    }
 
    public class PersonalInfoModel
    {
        public DemographicsModel Demographics { get; set; } = new DemographicsModel();
        public MedicalHistoryModel MedicalHistory { get; set; } = new MedicalHistoryModel();
        public AllergiesAndIntolerancesModel AllergiesAndIntolerances { get; set; } = new AllergiesAndIntolerancesModel();
        public CurrentMedicationsModel CurrentMedications { get; set; } = new CurrentMedicationsModel();
        public OrganFunctionModel OrganFunction { get; set; } = new OrganFunctionModel();
        public LifestyleModel Lifestyle { get; set; } = new LifestyleModel();
        public SpecialInfoModel SpecialInfo { get; set; } = new SpecialInfoModel();
    }

    public class DemographicsModel
    {
        public string DateOfBirth { get; set; } = string.Empty;
        public string Gender { get; set; } = string.Empty;
        public double WeightKg { get; set; }
        public double HeightCm { get; set; }
        public PregnancyBreastfeedingModel PregnancyBreastfeeding { get; set; } = new PregnancyBreastfeedingModel();
    }

    public class PregnancyBreastfeedingModel
    {
        public bool IsPregnant { get; set; }
        public bool IsBreastfeeding { get; set; }
        public int GestationalWeek { get; set; }
    }

    public class MedicalHistoryModel
    {
        public List<ConditionModel> CurrentChronicConditions { get; set; } = new List<ConditionModel>();
        public List<SurgeryModel> PastSurgeries { get; set; } = new List<SurgeryModel>();
        public List<FamilyConditionModel> FamilyGeneticConditions { get; set; } = new List<FamilyConditionModel>();
        public List<ConditionModel> SignificantPastConditions { get; set; } = new List<ConditionModel>();
    }

    public class ConditionModel
    {
        public string Name { get; set; } = string.Empty;
        public int DiagnosedYear { get; set; }
    }

    public class SurgeryModel
    {
        public string Procedure { get; set; } = string.Empty;
        public int Year { get; set; }
    }

    public class FamilyConditionModel
    {
        public string Condition { get; set; } = string.Empty;
        public string Relation { get; set; } = string.Empty;
    }

    public class AllergiesAndIntolerancesModel
    {
        public List<AllergyModel> DrugAllergies { get; set; } = new List<AllergyModel>();
        public List<AllergyModel> FoodAllergies { get; set; } = new List<AllergyModel>();
        public List<AllergyModel> OtherAllergies { get; set; } = new List<AllergyModel>();
        public List<IntoleranceModel> Intolerances { get; set; } = new List<IntoleranceModel>();
    }

    public class AllergyModel
    {
        public string Substance { get; set; } = string.Empty;
        public string Reaction { get; set; } = string.Empty;
        public string Severity { get; set; } = string.Empty;
    }

    public class IntoleranceModel
    {
        public string Substance { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
    }

    public class CurrentMedicationsModel
    {
        public List<MedicationModel> RegularMedications { get; set; } = new List<MedicationModel>();
        public List<SupplementModel> SupplementsVitamins { get; set; } = new List<SupplementModel>();
        public List<SupplementModel> HerbalOrTraditional { get; set; } = new List<SupplementModel>();
    }

    public class MedicationModel
    {
        public string Name { get; set; } = string.Empty;
        public string Dose { get; set; } = string.Empty;
        public string Frequency { get; set; } = string.Empty;
        public string Route { get; set; } = string.Empty;
        public string StartDate { get; set; } = string.Empty;
    }

    public class SupplementModel
    {
        public string Name { get; set; } = string.Empty;
        public string Dose { get; set; } = string.Empty;
        public string Frequency { get; set; } = string.Empty;
    }

    public class OrganFunctionModel
    {
        public LiverModel Liver { get; set; } = new LiverModel();
        public KidneyModel Kidney { get; set; } = new KidneyModel();
        public List<string> DigestiveIssues { get; set; } = new List<string>();
    }

    public class LiverModel
    {
        public string Status { get; set; } = string.Empty;
        public int Alt { get; set; }
        public int Ast { get; set; }
    }

    public class KidneyModel
    {
        public int Egfr { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    public class LifestyleModel
    {
        public string Diet { get; set; } = string.Empty;
        public string PhysicalActivityLevel { get; set; } = string.Empty;
        public string SmokingStatus { get; set; } = string.Empty;
        public string AlcoholConsumption { get; set; } = string.Empty;
        public SleepModel Sleep { get; set; } = new SleepModel();
    }

    public class SleepModel
    {
        public int AverageHours { get; set; }
        public string Quality { get; set; } = string.Empty;
    }

    public class SpecialInfoModel
    {
        public string BloodType { get; set; } = string.Empty;
        public List<ImmunityModel> ImmunityStatus { get; set; } = new List<ImmunityModel>();
        public string CulturalRestrictions { get; set; } = string.Empty;
    }

    public class ImmunityModel
    {
        public string Vaccine { get; set; } = string.Empty;
        public bool Completed { get; set; }
        public string LastDoseDate { get; set; } = string.Empty;
    }

    public class HealthAnalysisSupportResponseModel
    {
        public string Status { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public HealthAnalysisSupportDataModel Data { get; set; } = new HealthAnalysisSupportDataModel();
    }

    public class HealthAnalysisSupportDataModel
    {
        public string Analysis { get; set; } = string.Empty;
    }
} 