using AutoMapper;
using CoreV2.Application.Features.Folder.Predicates;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Filters.Folder;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Validations.Common;
using MediatR;
using Microsoft.AspNetCore.Http;

namespace CoreV2.Application.Features.Folder.Commands
{
    public class DeleteFolderCommand : BaseFields, IRequest<ulong>
    {
        [RequireIdValidation(ErrorMessage = "Please select a folder")]
        public required ulong Id { get; set; }

        public class DeleteFolderCommandHandler : IRequestHandler<DeleteFolderCommand, ulong>
        {
            private readonly IFolderRepository _folderRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;

            public DeleteFolderCommandHandler(IFolderRepository folderRepository,
                IUnitOfWork unitOfWork,
                IMapper mapper)
            {
                _folderRepository = folderRepository;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
            }

            public async Task<ulong> Handle(DeleteFolderCommand command, CancellationToken cancellationToken)
            {
                var filter = _mapper.Map<FolderCommandFilter>(command);
                var predicate = FolderPredicate.BaseCommandFilter(filter);
                var folder = await _folderRepository.GetOne(filter: predicate);

                if (folder == null)
                {
                    throw new BadHttpRequestException("This folder is not valid");
                }

                if (folder.IsDefault == 1)
                {
                    throw new BadHttpRequestException("You cannot remove the default folder");
                }

                var dateNow = UtilsHelper.DateNow();

                folder.Status = Convert.ToInt32(AppEnums.NormalStatus.Remove);
                folder.DeleteDate = dateNow;
                folder.DeleteUser = command.UserId;

                _folderRepository.Update(folder);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return folder.Id;
            }
        }
    }
}

