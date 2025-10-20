using CoreV2.Application.Features.TranslationHistory.Predicates;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.TranslationHistory.Commands
{
    public class DeleteTranslationHistoryCommand : BaseFields, IRequest<Response<string>>
    {
        [Required(ErrorMessage = "Id is required")]
        public ulong Id { get; set; }

        public class DeleteTranslationHistoryCommandHandler : IRequestHandler<DeleteTranslationHistoryCommand, Response<string>>
        {
            private readonly ITranslationHistoryRepository _translationHistoryRepository;
            private readonly IUnitOfWork _unitOfWork;

            public DeleteTranslationHistoryCommandHandler(
                ITranslationHistoryRepository translationHistoryRepository,
                IUnitOfWork unitOfWork)
            {
                _translationHistoryRepository = translationHistoryRepository;
                _unitOfWork = unitOfWork;
            }

            public async Task<Response<string>> Handle(DeleteTranslationHistoryCommand command, CancellationToken cancellationToken)
            {
                var dateNow = UtilsHelper.DateNow();

                // Tìm translation history
                var predicate = TranslationHistoryPredicate.BaseCommandFilter(command.Id, command);
                var translationHistory = await _translationHistoryRepository.GetOne(predicate);

                if (translationHistory == null)
                {
                    throw new BadHttpRequestException("Translation history not found");
                }

                // Kiểm tra quyền sở hữu - chỉ cho phép user xóa translation history của chính mình
                if (translationHistory.UserId != command.UserId)
                {
                    throw new BadHttpRequestException("You don't have permission to delete this translation history");
                }

                // Soft delete - cập nhật status thành Remove
                translationHistory.Status = Convert.ToInt32(AppEnums.NormalStatus.Remove);
                translationHistory.UpdateDate = dateNow;
                translationHistory.UpdateUser = command.UserId;
                translationHistory.DeleteDate = dateNow;
                translationHistory.DeleteUser = command.UserId;

                _translationHistoryRepository.Update(translationHistory);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return new Response<string>(AppEnums.ResponseResult.SUCCESS)
                {
                    Message = "Translation history deleted successfully"
                };
            }
        }
    }
} 