using System.ComponentModel.DataAnnotations;
using CoreV2.Application.Repositories.Base;
using CoreV2.Application.Repositories;
using MediatR;
using Swashbuckle.AspNetCore.Annotations;
using CoreV2.Domain.Constants;

namespace CoreV2.Application.Features.MenuTranslation.Commands
{
    public class UpdateTranslatrionHistoryCommand : IRequest<bool>
    {
        [Required]
        public ulong Id { get; set; }
        [SwaggerIgnore]
        [Required]
        public ulong UserId { get; set; }
        public string? Name { get; set; }
        public string? Status { get; set; }
    }

    public class UpdateTranslatrionHistoryCommandHandler : IRequestHandler<UpdateTranslatrionHistoryCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMenuTranslationRepository _menuTranslationRepository;

        public UpdateTranslatrionHistoryCommandHandler(IUnitOfWork unitOfWork, IMenuTranslationRepository menuTranslationRepository)
        {
            _unitOfWork = unitOfWork;
            _menuTranslationRepository = menuTranslationRepository;
        }
        public async Task<bool> Handle(UpdateTranslatrionHistoryCommand command, CancellationToken cancellationToken)
        {
            var menuTranslation = await _menuTranslationRepository.GetOne(
                filter: x => x.Id == command.Id && x.UserId == command.UserId && x.Status == (int)AppEnums.NormalStatus.Active,
                cancellationToken: cancellationToken
            );
            if (menuTranslation == null)
            {
                return false;
            }

            // menuTranslation.Name = request.Name;
            menuTranslation.Status = (int)AppEnums.NormalStatus.Active;
            _menuTranslationRepository.Update(menuTranslation);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return true;
        }
    }
}