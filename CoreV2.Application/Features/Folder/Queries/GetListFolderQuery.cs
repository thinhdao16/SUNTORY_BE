using AutoMapper;
using AutoMapper.QueryableExtensions;
using CoreV2.Application.Features.Folder.Predicates;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Filters.Folder;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Folder;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CoreV2.Application.Features.Folder.Queries
{
    public class GetListFolderQuery : BaseFields, IRequest<List<FolderListModel>>
    {
        public class GetListFolderQueryHandler : IRequestHandler<GetListFolderQuery, List<FolderListModel>>
        {
            private readonly IFolderRepository _folderRepository;
            private readonly IMapper _mapper;

            public GetListFolderQueryHandler(IFolderRepository folderRepository,
                IMapper mapper)
            {
                _folderRepository = folderRepository;
                _mapper = mapper;
            }

            public async Task<List<FolderListModel>> Handle(GetListFolderQuery query, CancellationToken cancellationToken)
            {
                var filter = _mapper.Map<FolderQueryFilter>(query);
                var predicate = FolderPredicate.BaseQueryFilter(filter);

                var folders = await _folderRepository.Get(filter: predicate,
                        orderBy: a => a.OrderBy(c => c.Status).OrderBy(c => c.Name))
                    .ProjectTo<FolderListModel>(_mapper.ConfigurationProvider)
                    .ToListAsync(cancellationToken);

                return folders;
            }
        }
    }
}

