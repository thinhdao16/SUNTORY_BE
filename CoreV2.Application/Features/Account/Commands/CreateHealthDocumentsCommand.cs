using AutoMapper;
using CoreV2.Application.Helpers;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Organization;
using MediatR;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Organization.Commands
{
    public class CreateHealthDocumentsCommand : BaseFields, IRequest<List<MediaOrganizationModel>>
    {
        [Required]
        public required List<IFormFile> Files { get; set; }

        public class CreateHealthDocumentsCommandHandler : IRequestHandler<CreateHealthDocumentsCommand, List<MediaOrganizationModel>>
        {
            private readonly IWebHostEnvironment _env;
            private readonly IMapper _mapper;
            private readonly string _webRoot;
            private readonly string _pathMedia;
            private readonly string _prefix;
            private readonly Config _config;
            private readonly UrlHelper _urlHelper;

            public CreateHealthDocumentsCommandHandler(
                IWebHostEnvironment env,
                IMapper mapper,
                IOptions<Config> config,
                UrlHelper urlHelper)
            {
                _env = env;
                _mapper = mapper;
                _webRoot = _env.WebRootPath;
                _prefix = "HealthDocuments";
                _pathMedia = Path.Combine(_webRoot, Constants.HealthDocumentsStorage.TrimStart('/'));
                _config = config.Value;
                _urlHelper = urlHelper;
            }

            public async Task<List<MediaOrganizationModel>> Handle(CreateHealthDocumentsCommand command, CancellationToken cancellationToken)
            {
                if (command.Files == null || command.Files.Count == 0)
                {
                    throw new BadHttpRequestException("Please input files to store");
                }

                // Validate file extensions
                var allowedExtensions = new[] { ".pdf", ".doc", ".docx", ".txt" };
                foreach (var file in command.Files)
                {
                    if (file != null && file.Length > 0)
                    {
                        var extension = Path.GetExtension(file.FileName)?.ToLowerInvariant();
                        if (string.IsNullOrEmpty(extension) || !allowedExtensions.Contains(extension))
                        {
                            throw new BadHttpRequestException($"File {file.FileName} not support, please upload file with extension: pdf, doc, docx, txt");
                        }
                    }
                }

                var dateNow = UtilsHelper.DateNow();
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
                            LinkImage = _urlHelper.BuildHealthDocumentsStorageUrl(_config.BaseUrl, fileName)
                        };

                        medium.Add(media);
                    }
                }

                return medium;
            }
        }
    }
}
