using AutoMapper;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Media;

namespace CoreV2.Application.Features.Media.Profiles
{
    public class MediaProfile : Profile
    {
        public MediaProfile()
        {
            CreateMap<Medium, MediaListModel>().ReverseMap();
        }
    }
}

