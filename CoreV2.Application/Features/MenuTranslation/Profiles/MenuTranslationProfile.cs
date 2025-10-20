using AutoMapper;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.MenuTranslation;
using CoreV2.Domain.Filters.Menu;
using CoreV2.Application.Features.MenuTranslation.Queries;

namespace CoreV2.Application.Features.MenuTranslation.Profiles
{
    public class MenuTranslationProfile : Profile
    {
        public MenuTranslationProfile()
        {
            CreateMap<MenuTranslationHistory, MenuTranslationHistoryModel>()
            .ForMember(des => des.Status, opt => opt.MapFrom(src => Convert.ToInt32(src.Status.Value)))
            .ReverseMap()
            .ForMember(des => des.Status, opt => opt.MapFrom(src => Convert.ToInt32(src.Status.Value)));

            CreateMap<LoadListTranslationHistoryQuery, MenuListQueryFilter>()
            .ForMember(des => des.Status, opt => opt.MapFrom(src => Convert.ToInt32(src.Status.Value)))
            .ReverseMap()
            .ForMember(des => des.Status, opt => opt.MapFrom(src => Convert.ToInt32(src.Status.Value)));
        }
    }
}