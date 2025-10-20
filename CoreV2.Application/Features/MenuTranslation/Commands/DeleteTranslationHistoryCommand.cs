using MediatR;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using System.ComponentModel.DataAnnotations;
using CoreV2.Domain.Constants;
using CoreV2.Application.Features.S3.Commands;
using CoreV2.Application.Features.Food.Commands;
using Swashbuckle.AspNetCore.Annotations;

namespace CoreV2.Application.Features.MenuTranslation.Commands
{
    public class DeleteTranslationHistoryCommand : IRequest<bool>
    {
        [SwaggerIgnore]
        [Required]
        public ulong UserId { get; set; }
        [Required]
        public ulong Id { get; set; }
    }

    public class DeleteTranslationHistoryCommandHandler : IRequestHandler<DeleteTranslationHistoryCommand, bool>
    {
        private readonly IMenuTranslationRepository _menuTranslationRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMediator _mediator;

        public DeleteTranslationHistoryCommandHandler(
            IMenuTranslationRepository menuTranslationRepository,
            IUnitOfWork unitOfWork,
            IMediator mediator)
        {
            _menuTranslationRepository = menuTranslationRepository;
            _unitOfWork = unitOfWork;
            _mediator = mediator;
        }
        public async Task<bool> Handle(DeleteTranslationHistoryCommand command, CancellationToken cancellationToken)
        {
            // Begin Transaction
            var (transactionId, transaction) = await _unitOfWork.BeginTransactionAsync(cancellationToken: cancellationToken);
            try
            {
                // Get Menu Translation
                var menuTranslation = await _menuTranslationRepository.GetOne(
                    filter: x => x.Id == command.Id && x.UserId == command.UserId && x.Status == (int)AppEnums.NormalStatus.Active,
                    cancellationToken: cancellationToken
                );
                if (menuTranslation == null)
                {
                    return false;
                }
                // Update status to remove
                menuTranslation.Status = (int)AppEnums.NormalStatus.Remove;
                _menuTranslationRepository.Update(menuTranslation);

                // Delete S3 File Info
                await _mediator.Send(new DeleteS3FileInfoCommand
                {
                    Id = menuTranslation.FileInfoId,
                    UserId = command.UserId
                }, cancellationToken);

                // Delete Foods Related
                await _mediator.Send(new DeleteFoodCommand
                {
                    HistoryId = command.Id
                }, cancellationToken);

                await _unitOfWork.SaveChangesAsync(cancellationToken);
                await _unitOfWork.CommitTransactionAsync(transactionId, cancellationToken);
            }
            catch (Exception ex)
            {
                await _unitOfWork.RollbackTransactionAsync(transactionId, cancellationToken);
                throw new Exception(ex.Message);
            }

            return true;
        }
    }
}