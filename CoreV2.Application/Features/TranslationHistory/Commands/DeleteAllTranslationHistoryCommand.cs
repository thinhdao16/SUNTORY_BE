using CoreV2.Application.Features.TranslationHistory.Predicates;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;
using MediatR;

namespace CoreV2.Application.Features.TranslationHistory.Commands
{
    public class DeleteAllTranslationHistoryCommand : BaseFields, IRequest<Response<string>>
    {
        public class DeleteAllTranslationHistoryCommandHandler : IRequestHandler<DeleteAllTranslationHistoryCommand, Response<string>>
        {
            private readonly ITranslationHistoryRepository _translationHistoryRepository;
            private readonly IUnitOfWork _unitOfWork;

            public DeleteAllTranslationHistoryCommandHandler(
                ITranslationHistoryRepository translationHistoryRepository,
                IUnitOfWork unitOfWork)
            {
                _translationHistoryRepository = translationHistoryRepository;
                _unitOfWork = unitOfWork;
            }

            public async Task<Response<string>> Handle(DeleteAllTranslationHistoryCommand command, CancellationToken cancellationToken)
            {
                var dateNow = UtilsHelper.DateNow();

                // Tìm tất cả translation history của user
                var predicate = TranslationHistoryPredicate.UserTranslationHistoryFilter(command.UserId, command);
                var translationHistories = _translationHistoryRepository.Get(predicate).ToList();

                if (!translationHistories.Any())
                {
                    return new Response<string>(AppEnums.ResponseResult.SUCCESS)
                    {
                        Message = "No translation history found to delete"
                    };
                }

                // Soft delete tất cả - cập nhật status thành Remove
                foreach (var translationHistory in translationHistories)
                {
                    translationHistory.Status = Convert.ToInt32(AppEnums.NormalStatus.Remove);
                    translationHistory.UpdateDate = dateNow;
                    translationHistory.UpdateUser = command.UserId;
                    translationHistory.DeleteDate = dateNow;
                    translationHistory.DeleteUser = command.UserId;

                    _translationHistoryRepository.Update(translationHistory);
                }

                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return new Response<string>(AppEnums.ResponseResult.SUCCESS)
                {
                    Message = $"All translation history deleted successfully. Total deleted: {translationHistories.Count()}"
                };
            }
        }
    }
} 