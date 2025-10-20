using AutoMapper;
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
using Microsoft.Extensions.Options;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Media.Commands
{
    public class CreateMediaByNewsCommand : BaseFields, IRequest<List<MediaListModel>>
    {
        [Required]
        public required List<IFormFile> Files { get; set; }

        public class CreateMediaByNewsCommandHandler : IRequestHandler<CreateMediaByNewsCommand, List<MediaListModel>>
        {
            private readonly IMediaRepository _mediaRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IWebHostEnvironment _env;
            private readonly IMapper _mapper;
            private readonly string _webRoot;
            private readonly string _pathMedia;
            private readonly string _prefix;
            private readonly Config _config;

            public CreateMediaByNewsCommandHandler(IMediaRepository mediaRepository,
                IUnitOfWork unitOfWork,
                IWebHostEnvironment env,
                IMapper mapper,
                IOptions<Config> config)
            {
                _mediaRepository = mediaRepository;
                _unitOfWork = unitOfWork;
                _env = env;
                _mapper = mapper;
                _webRoot = _env.WebRootPath;
                _prefix = "Media";
                _pathMedia = Path.Combine(_webRoot, "ht", "data", "image");
                _config = config.Value;
            }

            public async Task<List<MediaListModel>> Handle(CreateMediaByNewsCommand command, CancellationToken cancellationToken)
            {
                if (command.Files == null || command.Files.Count == 0)
                {
                    throw new BadHttpRequestException("Please input files to store");
                }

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
                        var fileNameStore = $"{_prefix}_{UtilsHelper.GenerateID()}_{UtilsHelper.DateStamp()}{extension}";

                        var path = Path.Combine(_pathMedia, fileNameStore);
                        using var fileStream = new FileStream(path, FileMode.Create);
                        await file.CopyToAsync(fileStream, cancellationToken);

                        var media = new Medium
                        {
                            Code = UtilsHelper.RandomString(30, true, true),
                            Name = file.FileName,
                            Image = $"/ht/data/image/{fileNameStore}",
                            Size = Convert.ToUInt64(file.Length),
                            Prefix = "Media",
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

                var medias = _mapper.Map<List<MediaListModel>>(medium);

                if (medias != null && medias.Count > 0)
                {
                    foreach (var item in medias)
                    {
                        item.Link = $"{_config.BaseUrl}{item.Image}";
                    }
                }

                return medias;
            }
        }
    }
}

