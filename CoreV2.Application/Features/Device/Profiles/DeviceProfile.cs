using AutoMapper;
using CoreV2.Domain.Models.Device;
using CoreV2.Application.Features.Device.Queries;
using CoreV2.Domain.Filters.Device;

namespace CoreV2.Application.Features.Device.Profiles
{
    public class DeviceProfile : Profile
    {
        public DeviceProfile()
        {
            CreateMap<Domain.Entities.Device, ListFirebaseTokenModel>()
                .ForMember(dest => dest.FirebaseToken, opt => opt.MapFrom(src => src.FirebaseToken))
                .ReverseMap()
                .ForMember(dest => dest.FirebaseToken, opt => opt.MapFrom(src => src.FirebaseToken));
            
            CreateMap<GetListFirebaseTokenQuery, FirebaseTokenQueryFilter>().ReverseMap();
        }
    }
}