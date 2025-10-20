using AutoMapper;
using CoreV2.Application.Features.Folder.Predicates;
using CoreV2.Application.Features.Folder.Queries;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Filters.Folder;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Folder;
using CoreV2.Domain.Validations.Common;
using MediatR;
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Folder.Commands
{
    public class UpdateFolderCommand : BaseFields, IRequest<FolderModel>
    {
        [RequireIdValidation(ErrorMessage = "Please select a folder")]
        public required ulong Id { get; set; }

        [Required(ErrorMessage = "Please enter the folder code")]
        public required string Code { get; set; }

        [Required(ErrorMessage = "Please enter the folder name")]
        public required string Name { get; set; }

        public string? Description { get; set; }
        public AppEnums.NormalStatus Status { get; set; }

        public class UpdateFolderCommandHandler : IRequestHandler<UpdateFolderCommand, FolderModel>
        {
            private readonly IFolderRepository _folderRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;
            private readonly IMediator _mediator;

            public UpdateFolderCommandHandler(IFolderRepository folderRepository,
                IUnitOfWork unitOfWork,
                IMapper mapper,
                IMediator mediator)
            {
                _folderRepository = folderRepository;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
                _mediator = mediator;
            }

            public async Task<FolderModel> Handle(UpdateFolderCommand command, CancellationToken cancellationToken)
            {
                var filter = _mapper.Map<FolderCommandFilter>(command);
                var predicate = FolderPredicate.BaseCommandFilter(filter);
                var folder = await _folderRepository.GetOne(filter: predicate);

                if (folder == null)
                {
                    throw new BadHttpRequestException("This folder is not valid");
                }

                command.Code = await _mediator.Send(new GenerateCodeFolderQuery
                {
                    Id = command.Id,
                    Code = command.Code.Trim(),
                }, cancellationToken);

                var dateNow = UtilsHelper.DateNow();

                folder.Code = command.Code.Trim();
                folder.Name = command.Name.Trim();
                folder.Description = command.Description?.Trim();
                folder.Status = Convert.ToInt32(command.Status);
                folder.UpdateDate = dateNow;
                folder.UpdateUser = command.UserId;

                _folderRepository.Update(folder);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return _mapper.Map<FolderModel>(folder);
            }
        }
    }
}

