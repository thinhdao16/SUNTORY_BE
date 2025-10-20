using AutoMapper;
using CoreV2.Application.Features.ApiKey.Commands;
using CoreV2.Application.Features.ApiKey.Queries;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Filters.ApiKey;
using CoreV2.Domain.Models.Account;
using CoreV2.Domain.Models.ApiKey;

namespace CoreV2.Application.Features.ApiKey.Profiles
{
    public class ApiKeyProfile : Profile
    {
        public ApiKeyProfile()
        {

            CreateMap<Domain.Entities.ApiKey, ApiKeyModel>().ReverseMap();
            CreateMap<Domain.Entities.ApiKey, ApiKeyListModel>().ReverseMap();

            // Query
            CreateMap<GetListApiKeyQuery, ApiKeyQueryFilter>().ReverseMap();
            CreateMap<GetDetailApiKeyQuery, ApiKeyQueryFilter>().ReverseMap();
            CreateMap<GetPaginationApiKeyQuery, ApiKeyQueryFilter>().ReverseMap();
            CreateMap<GetAdminPaginationApiKeyQuery, ApiKeyQueryFilter>().ReverseMap();

            //Query outside
            CreateMap<GetDetailByUserOrganizationlApiKeyQuery, ApiKeyQueryFilter>().ReverseMap();

            // Command
            CreateMap<CreateApiKeyCommand, ApiKeyCommandFilter>().ReverseMap();
            CreateMap<AddApiKeyCommand, ApiKeyCommandFilter>().ReverseMap();
            CreateMap<UpdateApiKeyCommand, ApiKeyCommandFilter>().ReverseMap();
            CreateMap<ReplaceApiKeyCommand, ApiKeyCommandFilter>().ReverseMap();
            CreateMap<DeleteApiKeyCommand, ApiKeyCommandFilter>().ReverseMap();
        }
    }
}

