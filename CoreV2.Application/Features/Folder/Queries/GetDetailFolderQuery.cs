using AutoMapper;
using CoreV2.Application.Features.Folder.Predicates;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Filters.Folder;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Folder;
using MediatR;

namespace CoreV2.Application.Features.Folder.Queries
{
    public class GetDetailFolderQuery : BaseDetailQuery, IRequest<FolderModel>
    {
        public class GetDetailFolderQueryHandler : IRequestHandler<GetDetailFolderQuery, FolderModel>
        {
            private readonly IFolderRepository _folderRepository;
            private readonly IMapper _mapper;

            public GetDetailFolderQueryHandler(IFolderRepository folderRepository,
                IMapper mapper)
            {
                _folderRepository = folderRepository;
                _mapper = mapper;
            }

            public async Task<FolderModel> Handle(GetDetailFolderQuery query, CancellationToken cancellationToken)
            {
                var filter = _mapper.Map<FolderQueryFilter>(query);
                var predicate = FolderPredicate.BaseQueryFilter(filter);
                var folder = await _folderRepository.GetOne<FolderModel>(filter: predicate);

                return folder;
            }
        }
    }
}

