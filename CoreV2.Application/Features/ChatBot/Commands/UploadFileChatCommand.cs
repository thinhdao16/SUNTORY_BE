using AutoMapper;
using CoreV2.Application.Features.S3.Commands;
using CoreV2.Application.Helpers;
using CoreV2.Application.Services;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Organization;
using MediatR;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.ChatBot.Commands
{
    public class UploadFileChatCommand : BaseFields, IRequest<List<MediaChatModel>>
    {
        [Required]
        public required List<IFormFile> Files { get; set; }
        public int? Width { get; set; }
        public int? Height { get; set; }

        public class UploadFileChatCommandHandler : IRequestHandler<UploadFileChatCommand, List<MediaChatModel>>
        {
            private readonly IMediator _mediator;
            private readonly IS3Service _s3Service;
            private readonly UrlHelper _urlHelper;
            // private readonly IWebHostEnvironment _env;
            // private readonly IMapper _mapper;
            // private readonly string _webRoot;
            // private readonly string _pathMedia;
            // private readonly string _prefix;
            // private readonly Config _config;

            public UploadFileChatCommandHandler(
                IMediator mediator,
                IS3Service s3Service,
                UrlHelper urlHelper)
                // IWebHostEnvironment env,
                // IMapper mapper,
                // IOptions<Config> config)
            {
                _mediator = mediator;
                _s3Service = s3Service;
                _urlHelper = urlHelper;
                // _env = env;
                // _mapper = mapper;
                // _webRoot = _env.WebRootPath;
                // _prefix = "FileChat";
                // _pathMedia = Path.Combine(_webRoot, Constants.FileChatStorage.TrimStart('/'));
                // _config = config.Value;
            }

            public async Task<List<MediaChatModel>> Handle(UploadFileChatCommand command, CancellationToken cancellationToken)
            {
                if (command.Files == null || command.Files.Count == 0)
                {
                    throw new BadHttpRequestException("Please input files");
                }

                // var dateNow = UtilsHelper.DateNow();
                var medium = new List<MediaChatModel>();

                foreach (var file in command.Files)
                {
                    if (file != null && file.Length > 0)
                    {
                        // Upload file to S3 using CreateS3FileInfoCommand
                        var createS3Command = new CreateS3FileInfoCommand
                        {
                            File = file,
                            UserId = command.UserId,
                            SubPath = "FileChat",
                            FileName = file.FileName
                        };

                        var s3FileInfo = await _mediator.Send(createS3Command, cancellationToken);
                        
                        // Get public URL from S3 key
                        var publicUrl = _s3Service.GetPublicUrlAsync(s3FileInfo.S3Key);

                        var media = new MediaChatModel
                        {
                            Name = s3FileInfo.S3Key, // Lưu S3 key thay vì fileName
                            LinkImage = publicUrl    // Public URL từ S3
                        };

                        medium.Add(media);

                        #region Comment - Logic cũ upload file local
                        /*
                        var exists = Directory.Exists(_pathMedia);
                        if (!exists)
                        {
                            Directory.CreateDirectory(_pathMedia);
                        }

                        var extension = Path.GetExtension(file.FileName);
                        var baseFileName = $"{_prefix}_{UtilsHelper.GenerateID()}_{UtilsHelper.DateStamp()}";
                        
                        // Kiểm tra xem file có phải là hình ảnh không và có truyền kích thước
                        string fileName;
                        if (IsImageFile(extension) && command.Width.HasValue && command.Height.HasValue)
                        {
                            fileName = $"{baseFileName}_{command.Width}x{command.Height}{extension}";
                        }
                        else
                        {
                            fileName = $"{baseFileName}{extension}";
                        }

                        var path = Path.Combine(_pathMedia, fileName);
                        using var fileStream = new FileStream(path, FileMode.Create);
                        await file.CopyToAsync(fileStream, cancellationToken);

                        var media = new MediaChatModel
                        {
                            Name = fileName,
                            LinkImage = _urlHelper.BuildFileChatStorageUrl(_config.BaseUrl, fileName)
                        };

                        medium.Add(media);
                        */
                        #endregion
                    }
                }

                return medium;
            }

            // Kiểm tra file hình ảnh
            // private static bool IsImageFile(string extension)
            // {
            //     var imageExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp", ".tiff", ".svg" };
            //     return imageExtensions.Contains(extension.ToLowerInvariant());
            // }
        }
    }
}
