using AutoMapper;
using CoreV2.Application.Features.Folder.Queries;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Folder;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Folder.Commands
{
    public class CreateFolderCommand : BaseFields, IRequest<FolderModel>
    {
        [Required(ErrorMessage = "Please enter the folder code")]
        public required string Code { get; set; }

        [Required(ErrorMessage = "Please enter the folder name")]
        public required string Name { get; set; }

        public string? Description { get; set; }
        public AppEnums.NormalStatus Status { get; set; }

        public class CreateFolderCommandHandler : IRequestHandler<CreateFolderCommand, FolderModel>
        {
            private readonly IFolderRepository _folderRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;
            private readonly IMediator _mediator;

            public CreateFolderCommandHandler(IFolderRepository folderRepository,
                IUnitOfWork unitOfWork,
                IMapper mapper,
                IMediator mediator)
            {
                _folderRepository = folderRepository;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
                _mediator = mediator;
            }

            public async Task<FolderModel> Handle(CreateFolderCommand command, CancellationToken cancellationToken)
            {
                command.Code = await _mediator.Send(new GenerateCodeFolderQuery { Code = command.Code.Trim() }, cancellationToken);

                var dateNow = UtilsHelper.DateNow();

                var folder = new Domain.Entities.Folder
                {
                    Code = command.Code.Trim(),
                    Name = command.Name.Trim(),
                    Description = command.Description?.Trim(),
                    Status = Convert.ToInt32(command.Status),
                    CreateDate = dateNow,
                    CreateUser = command.UserId,
                };

                if (command.UserType.IsOrganizationUser())
                {
                    command.OrganizationId = command.OrganizationId;
                }

                _folderRepository.Add(folder);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return _mapper.Map<FolderModel>(folder);
            }
        }
    }
}

