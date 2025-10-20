using CoreV2.Application.Repositories.Base;
using CoreV2.Application.Repositories;
using MediatR;
using CoreV2.Domain.Constants;

namespace CoreV2.Application.Features.Food.Commands
{
    public class DeleteFoodCommand : IRequest<bool>
    {
        public ulong HistoryId { get; set; }
    }

    public class DeleteFoodCommandHandler : IRequestHandler<DeleteFoodCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IFoodRepository _foodRepository;

        public DeleteFoodCommandHandler(IUnitOfWork unitOfWork, IFoodRepository foodRepository)
        {
            _unitOfWork = unitOfWork;
            _foodRepository = foodRepository;
        }
        public async Task<bool> Handle(DeleteFoodCommand request, CancellationToken cancellationToken)
        {
            var foods = _foodRepository.Get(
                filter: x => x.HistoryId == request.HistoryId && x.Status == (int)AppEnums.NormalStatus.Active
            );
            if (foods.Any())
            {
                foreach (var food in foods)
                {
                    food.Status = (int)AppEnums.NormalStatus.Remove;
                    _foodRepository.Update(food);
                }
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }
            return true;
        }
    }
}