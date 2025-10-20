using MediatR;
using CoreV2.Domain.Entities;
using System.ComponentModel.DataAnnotations;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using CoreV2.Application.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using CoreV2.Domain.Models.S3;
using Swashbuckle.AspNetCore.Annotations;
using AutoMapper;

namespace CoreV2.Application.Features.S3.Commands
{
    public class CreateS3FileInfoCommand : IRequest<S3FileInfoModel>
    {
        [Required]
        public IFormFile File { get; set; }
        public string? FileName { get; set; }
        public string? SubPath { get; set; }

        [Required]
        [SwaggerIgnore]
        public ulong UserId { get; set; }
        public ulong? ChatMessageId { get; set; } = null;

        public class CreateS3FileInfoCommandHandler : IRequestHandler<CreateS3FileInfoCommand, S3FileInfoModel>
        {
            private readonly IS3FileInfoRepository _s3FileInfoRepository;
            private readonly IUserRepository _userRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IS3Service _s3Service;
            private readonly IMapper _mapper;
            private readonly S3ConfigModel _s3Config;

            public CreateS3FileInfoCommandHandler(
                IS3FileInfoRepository s3FileInfoRepository,
                IUserRepository userRepository,
                IUnitOfWork unitOfWork,
                IS3Service s3Service,
                IOptions<S3ConfigModel> s3Config,
                IMapper mapper)
            {
                _s3FileInfoRepository = s3FileInfoRepository;
                _userRepository = userRepository;
                _unitOfWork = unitOfWork;
                _s3Service = s3Service;
                _s3Config = s3Config.Value;
                _mapper = mapper;
            }

            public async Task<S3FileInfoModel> Handle(CreateS3FileInfoCommand command, CancellationToken cancellationToken)
            {
                var uuId = Guid.NewGuid().ToString();
                var extension = Path.GetExtension(command.File.FileName);
                string fileName = $"file_{uuId}{extension}";

                // Upload file to S3
                var s3Key = await _s3Service.UploadFileAsync(command.File, command.SubPath, fileName, cancellationToken);
                if (string.IsNullOrWhiteSpace(s3Key))
                {
                    throw new Exception("Failed to upload file to S3");
                }

                var s3FileInfo = new S3fileInfo
                {
                    UserId = command.UserId,
                    ChatMessageId = command.ChatMessageId > 0 ? command.ChatMessageId : null,
                    S3bucketName = _s3Config.BucketName,
                    S3key = s3Key,
                    S3region = null,
                    FileType = command.File.ContentType,
                    FileSize = command.File.Length,
                    FileName = fileName,
                    IsPublic = 0,
                    Status = Convert.ToInt32(AppEnums.NormalStatus.Active),
                    CreateDate = DateTime.UtcNow,
                    CreateUser = command.UserId,
                };
                _s3FileInfoRepository.Add(s3FileInfo);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return _mapper.Map<S3FileInfoModel>(s3FileInfo);
            }
        }
    }
}