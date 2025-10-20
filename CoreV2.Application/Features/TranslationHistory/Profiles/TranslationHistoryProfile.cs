using AutoMapper;
using CoreV2.Domain.Models.Translation;

namespace CoreV2.Application.Features.TranslationHistory.Profiles
{
    public class TranslationHistoryProfile : Profile
    {
        public TranslationHistoryProfile()
        {
            CreateMap<Domain.Entities.TranslationHistory, TranslationHistoryListModel>().ReverseMap();
        }
    }
} 