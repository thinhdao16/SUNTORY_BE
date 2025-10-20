using AutoMapper;
using CoreV2.Domain.Models.Language;

namespace CoreV2.Application.Features.Language.Profiles
{
    public class LanguageProfile : Profile
    {
        public LanguageProfile()
        {
            CreateMap<Domain.Entities.Language, LanguageModel>().ReverseMap();
            CreateMap<Domain.Entities.Language, LanguageListModel>().ReverseMap();
            CreateMap<Domain.Entities.Language, LanguageSelectionModel>().ReverseMap();
        }
    }
}

