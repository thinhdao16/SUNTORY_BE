using AutoMapper;
using CoreV2.Domain.Models.Folder;

namespace CoreV2.Application.Features.Folder.Profiles
{
    public class FolderProfile : Profile
    {
        public FolderProfile()
        {
            CreateMap<Domain.Entities.Folder, FolderModel>().ReverseMap();
            CreateMap<Domain.Entities.Folder, FolderListModel>().ReverseMap();
        }
    }
}

