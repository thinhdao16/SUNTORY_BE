using AutoMapper;
using CoreV2.Application.Features.TranslationLanguage.Queries;
using CoreV2.Domain.Filters.TranslationLanguage;
using CoreV2.Domain.Models.Translation;

namespace CoreV2.Application.Features.TranslationLanguage.Profiles
{
    public class TranslationLanguageProfile : Profile
    {
        public TranslationLanguageProfile()
        {
            CreateMap<Domain.Entities.TranslationLanguage, TranslationLanguageListModel>()
                .ReverseMap();

            // Query
            CreateMap<GetListTranslationLanguageQuery, TranslationLanguageQueryFilter>().ReverseMap();
        }
    }
} 