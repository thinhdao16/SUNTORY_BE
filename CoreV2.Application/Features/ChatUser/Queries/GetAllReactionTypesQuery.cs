using AutoMapper;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Chat;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CoreV2.Application.Features.ChatUser.Queries
{
    public class GetAllReactionTypesQuery : IRequest<List<ReactionTypeListModel>>
    {
        public class GetAllReactionTypesQueryHandler : IRequestHandler<GetAllReactionTypesQuery, List<ReactionTypeListModel>>
        {
            private readonly IReactionTypeRepository _reactionTypeRepository;
            private readonly IMapper _mapper;

            public GetAllReactionTypesQueryHandler(
                IReactionTypeRepository reactionTypeRepository,
                IMapper mapper)
            {
                _reactionTypeRepository = reactionTypeRepository;
                _mapper = mapper;
            }

            public async Task<List<ReactionTypeListModel>> Handle(GetAllReactionTypesQuery query, CancellationToken cancellationToken)
            {
                var reactionTypes = _reactionTypeRepository.Get(
                    filter: rt => rt.DeleteDate == null && rt.Status == (int)AppEnums.NormalStatus.Active,
                    orderBy: rt => rt.OrderBy(r => r.OrderView).ThenBy(r => r.Id));

                var reactionTypesList = await reactionTypes.ToListAsync(cancellationToken);

                return _mapper.Map<List<ReactionTypeListModel>>(reactionTypesList);
            }
        }
    }
} 