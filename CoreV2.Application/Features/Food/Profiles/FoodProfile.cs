using AutoMapper;
using CoreV2.Domain.Models.Food;
using CoreV2.Application.Features.Food.Queries;
using CoreV2.Domain.Filters.Food;

    namespace CoreV2.Application.Features.Food.Profiles
{
    public class FoodProfile : Profile
    {
        public FoodProfile()
        {
            CreateMap<CoreV2.Domain.Entities.Food, FoodModel>()
            .ForMember(des => des.Status, opt => opt.MapFrom(src => Convert.ToInt32(src.Status.Value)))
            .ReverseMap()
            .ForMember(des => des.Status, opt => opt.MapFrom(src => Convert.ToInt32(src.Status.Value)));

            CreateMap<ListFoodQuery, ListFoodQueryFilter>()
            .ForMember(des => des.Status, opt => opt.MapFrom(src => Convert.ToInt32(src.Status.Value)))
            .ReverseMap()
            .ForMember(des => des.Status, opt => opt.MapFrom(src => Convert.ToInt32(src.Status.Value)));
        }
    }
}   