using MediatR;
using System.ComponentModel.DataAnnotations;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using Microsoft.AspNetCore.Http;

namespace CoreV2.Application.Features.S3.Commands
{
    public class DeleteS3FileInfoCommand : IRequest<bool>
    {
        [Required]
        public ulong Id { get; set; }

        [Required]
        public ulong UserId { get; set; }

        public class DeleteS3FileInfoCommandHandler : IRequestHandler<DeleteS3FileInfoCommand, bool>
        {
            private readonly IS3FileInfoRepository _s3FileInfoRepository;
            private readonly IUnitOfWork _unitOfWork;

            public DeleteS3FileInfoCommandHandler(
                IS3FileInfoRepository s3FileInfoRepository,
                IUnitOfWork unitOfWork)
            {
                _s3FileInfoRepository = s3FileInfoRepository;
                _unitOfWork = unitOfWork;
            }

            public async Task<bool> Handle(DeleteS3FileInfoCommand command, CancellationToken cancellationToken)
            {
                var s3FileInfo = await _s3FileInfoRepository.GetOne(
                    filter: s => s.Id == command.Id && s.UserId == command.UserId && s.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove),
                    cancellationToken: cancellationToken);
                if (s3FileInfo == null)
                {
                    throw new Exception("S3 file info not found");
                }

                s3FileInfo.Status = Convert.ToInt32(AppEnums.NormalStatus.Remove);
                s3FileInfo.DeleteDate = DateTime.UtcNow;
                s3FileInfo.DeleteUser = command.UserId;

                _s3FileInfoRepository.Update(s3FileInfo);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return true;
            }
        }

    }
}