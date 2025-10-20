using AutoMapper;
using CoreV2.Application.Helpers;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Media;
using CoreV2.Domain.Models.Organization;
using MediatR;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Organization.Commands
{
    public class CreateLogoOrganizationCommand : BaseFields, IRequest<List<MediaOrganizationModel>>
    {
        [Required]
        public required List<IFormFile> Files { get; set; }

        public class CreateLogoOrganizationCommandHandler : IRequestHandler<CreateLogoOrganizationCommand, List<MediaOrganizationModel>>
        {
            private readonly IWebHostEnvironment _env;
            private readonly Config _config;
            private readonly string _webRoot;
            private readonly string _pathMedia;
            private readonly string _prefix;

            public CreateLogoOrganizationCommandHandler(IWebHostEnvironment env,
                IOptions<Config> config)
            {
                _env = env;
                _webRoot = _env.WebRootPath;
                _prefix = "Logo";
                _pathMedia = Path.Combine(_webRoot, "ht", "data", "image", "organization");
                _config = config.Value;
            }

            public async Task<List<MediaOrganizationModel>> Handle(CreateLogoOrganizationCommand command, CancellationToken cancellationToken)
            {
                if (command.Files == null || command.Files.Count == 0)
                {
                    throw new BadHttpRequestException("Please input files to store");
                }

                var medium = new List<MediaOrganizationModel>();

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
                        var fileName = $"{_prefix}_{UtilsHelper.GenerateID()}_{UtilsHelper.DateStamp()}{extension}";

                        var path = Path.Combine(_pathMedia, fileName);
                        using var fileStream = new FileStream(path, FileMode.Create);
                        await file.CopyToAsync(fileStream, cancellationToken);

                        var media = new MediaOrganizationModel
                        {
                            Name = fileName,
                            LinkImage = $"{_config.BaseUrl}/ht/data/image/organization/{fileName}"
                        };

                        medium.Add(media);
                    }
                }

                return medium;
            }
        }
    }
}
