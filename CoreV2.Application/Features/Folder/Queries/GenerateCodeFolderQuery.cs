using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CoreV2.Application.Features.Folder.Queries
{
    public class GenerateCodeFolderQuery : BaseFields, IRequest<string>
    {
        public ulong Id { get; set; }
        public string? Code { get; set; }

        public class GenerateCodeFolderQueryHandler : IRequestHandler<GenerateCodeFolderQuery, string>
        {
            private readonly IFolderRepository _folderRepository;

            public GenerateCodeFolderQueryHandler(IFolderRepository folderRepository)
            {
                _folderRepository = folderRepository;
            }

            public async Task<string> Handle(GenerateCodeFolderQuery query, CancellationToken cancellationToken)
            {
                var hashCode = query.Code;

                do
                {
                    if (string.IsNullOrEmpty(hashCode))
                    {
                        hashCode = UtilsHelper.RandomString(50, true);
                    }

                    var predicate = PredicateBuilder.True<Domain.Entities.Folder>();
                    predicate = predicate.And(a => a.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove) && a.Code == hashCode);

                    if (query.Id > 0)
                    {
                        predicate = predicate.And(a => a.Id != query.Id);
                    }

                    var exists = await _folderRepository.Get(predicate).AnyAsync();

                    if (exists == true)
                    {
                        hashCode = "";
                    }
                }
                while (string.IsNullOrEmpty(hashCode));

                return hashCode;
            }
        }
    }
}

