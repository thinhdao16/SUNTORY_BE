using AutoMapper;
using CoreV2.Application.Features.Folder.Predicates;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Filters.Folder;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.AspNetCore.Http;

namespace CoreV2.Application.Features.Folder.Queries
{
    public class CheckValidFolderQuery : BaseDetailQuery, IRequest<bool>
    {
        public class CheckValidFolderQueryHandler : IRequestHandler<CheckValidFolderQuery, bool>
        {
            private readonly IFolderRepository _folderRepository;
            private readonly IMapper _mapper;

            public CheckValidFolderQueryHandler(IFolderRepository folderRepository,
                IMapper mapper)
            {
                _folderRepository = folderRepository;
                _mapper = mapper;
            }

            public async Task<bool> Handle(CheckValidFolderQuery query, CancellationToken cancellationToken)
            {
                var filter = _mapper.Map<FolderQueryFilter>(query);
                var predicate = FolderPredicate.BaseQueryFilter(filter);
                var folder = await _folderRepository.GetOne(filter: predicate);

                if (folder == null)
                {
                    throw new BadHttpRequestException("This folder is not valid");
                }

                return folder != null;
            }
        }
    }
}

