using AutoMapper;
using CoreV2.Application.Features.Folder.Queries;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Media;
using MediatR;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Media.Commands
{
    public class CreatePrefixMediaCommand : BaseFields, IRequest<List<MediaListModel>>
    {
        [Required]
        public required List<IFormFile> Files { get; set; }

        [Required]
        public required string Prefix { get; set; }

        [Required]
        public required ulong FolderId { get; set; }

        public class CreatePrefixMediaCommandHandler : IRequestHandler<CreatePrefixMediaCommand, List<MediaListModel>>
        {
            private readonly IMediaRepository _mediaRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMediator _mediator;
            private readonly IHostEnvironment _env;
            private readonly IMapper _mapper;
            private readonly string _webRoot;
            private readonly string _pathMedia;

            public CreatePrefixMediaCommandHandler(IMediaRepository mediaRepository,
                IUnitOfWork unitOfWork,
                IMediator mediator,
                IWebHostEnvironment env,
                IMapper mapper)
            {
                _mediaRepository = mediaRepository;
                _unitOfWork = unitOfWork;
                _mediator = mediator;
                _env = env;
                _mapper = mapper;
                _webRoot = env.WebRootPath;
                _pathMedia = Path.Combine(_webRoot, "Store", "Media");
            }

            public async Task<List<MediaListModel>> Handle(CreatePrefixMediaCommand command, CancellationToken cancellationToken)
            {
                if (command.Files == null || command.Files.Count == 0)
                {
                    throw new BadHttpRequestException("Please input files to store");
                }

                await _mediator.Send(new CheckValidFolderQuery { Id = command.FolderId }, cancellationToken);

                var dateNow = UtilsHelper.DateNow();
                var medium = new List<Medium>();

                foreach (var file in command.Files)
                {
                    if (file != null && file.Length > 0)
                    {
                        var exists = Directory.Exists(_pathMedia);
                        if (!exists)
                        {
                            Directory.CreateDirectory(_pathMedia);
                        }

                        var extension = Path.GetExtension(file.FileName);
                        var fileNameStore = $"{command.Prefix.Trim()}_{UtilsHelper.GenerateID()}_{UtilsHelper.DateStamp()}{extension}";

                        var path = Path.Combine(_pathMedia, command.Prefix, fileNameStore);
                        using var fileStream = new FileStream(path, FileMode.Create);
                        await file.CopyToAsync(fileStream, cancellationToken);

                        var media = new Medium
                        {
                            Code = UtilsHelper.RandomString(30, withTimeStamp: true),
                            Name = file.FileName,
                            Image = fileNameStore,
                            Size = Convert.ToUInt64(file.Length),
                            FolderId = command.FolderId,
                            Prefix = command.Prefix.Trim(),
                            Status = Convert.ToInt32(AppEnums.NormalStatus.Active),
                            CreateDate = dateNow,
                            CreateUser = command.UserId,
                        };

                        if (command.UserType.IsOrganizationUser())
                        {
                            media.OrganizationId = command.OrganizationId;
                        }

                        medium.Add(media);
                    }
                }

                await _mediaRepository.AddRangeAsync(medium, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return _mapper.Map<List<MediaListModel>>(medium);
            }
        }
    }
}

