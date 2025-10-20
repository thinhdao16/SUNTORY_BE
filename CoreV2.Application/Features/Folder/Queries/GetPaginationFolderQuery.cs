using AutoMapper;
using CoreV2.Application.Features.Folder.Predicates;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Filters.Folder;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Folder;
using MediatR;

namespace CoreV2.Application.Features.Folder.Queries
{
    public class GetPaginationFolderQuery : BasePaginationQuery, IRequest<Paged<List<FolderListModel>>>
    {
        public class GetPaginationFolderQueryHandler : IRequestHandler<GetPaginationFolderQuery, Paged<List<FolderListModel>>>
        {
            private readonly IFolderRepository _folderRepository;
            private readonly IMapper _mapper;

            public GetPaginationFolderQueryHandler(IFolderRepository folderRepository,
                IMapper mapper)
            {
                _folderRepository = folderRepository;
                _mapper = mapper;
            }

            public async Task<Paged<List<FolderListModel>>> Handle(GetPaginationFolderQuery query, CancellationToken cancellationToken)
            {
                var filter = _mapper.Map<FolderQueryFilter>(query);
                var predicate = FolderPredicate.BaseQueryFilter(filter);

                var paged = await _folderRepository.GetPagination(
                    filter: predicate,
                    orderBy: a => a.OrderBy(c => c.Status).OrderBy(c => c.Name),
                    pageNumber: query.PageNumber,
                    pageSize: query.PageSize);

                var folders = paged.ProjectToList<Domain.Entities.Folder, FolderListModel>(_mapper.ConfigurationProvider);

                return folders;
            }
        }
    }
}

