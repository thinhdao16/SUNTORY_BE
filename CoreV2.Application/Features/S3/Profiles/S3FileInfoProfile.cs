using AutoMapper;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.S3;
using CoreV2.Domain.Filters.S3;
using CoreV2.Application.Features.S3.Queries;

namespace CoreV2.Application.Features.S3.Profiles
{
    public class S3FileInfoProfile : Profile
    {
        public S3FileInfoProfile()
        {
            CreateMap<S3fileInfo, S3FileInfoModel>().ReverseMap();

            CreateMap<S3FileInfoQuery, S3FileInfoQueryFilter>().ReverseMap();
            
            CreateMap<GetS3KeysQuery, S3KeysQueryFilter>().ReverseMap();
            
            CreateMap<S3fileInfo, S3KeyModel>()
                .ForMember(dest => dest.Key, opt => opt.MapFrom(src => src.S3key))
                .ReverseMap()
                .ForMember(dest => dest.S3key, opt => opt.MapFrom(src => src.Key));
            
        }
    }
}