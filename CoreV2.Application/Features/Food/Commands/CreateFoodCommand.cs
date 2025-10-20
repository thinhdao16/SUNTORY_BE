using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using MediatR;


namespace CoreV2.Application.Features.Food.Commands
{
    public class CreateFoodCommand : IRequest<Domain.Entities.Food>
    {
        public Domain.Entities.Food Food { get; set; }
    }

    public class CreateFoodCommandHandler : IRequestHandler<CreateFoodCommand, Domain.Entities.Food>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IFoodRepository _foodRepository;

        public CreateFoodCommandHandler(IUnitOfWork unitOfWork, IFoodRepository foodRepository)
        {
            _unitOfWork = unitOfWork;
            _foodRepository = foodRepository;
        }

        public async Task<Domain.Entities.Food> Handle(CreateFoodCommand request, CancellationToken cancellationToken)
        {
            _foodRepository.Add(request.Food);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return request.Food;
        }
    }
}