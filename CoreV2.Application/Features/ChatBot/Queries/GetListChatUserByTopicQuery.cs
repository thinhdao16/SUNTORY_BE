using AutoMapper;
using AutoMapper.QueryableExtensions;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoreV2.Application.Features.ChatBot.Queries
{
    public class GetListChatUserByTopicQuery : BaseFields, IRequest<List<ChatInfoModel>>
    {
        public ulong UserId { get; set; }
        public int? Topic { get; set; }
        public string? Keyword { get; set; }

        public class GetListChatUserByTopicQueryHandler : IRequestHandler<GetListChatUserByTopicQuery, List<ChatInfoModel>>
        {
            private readonly IChatParticipantRepository _chatParticipantRepository;
            private readonly IMapper _mapper;

            public GetListChatUserByTopicQueryHandler(IChatParticipantRepository chatParticipantRepository, IMapper mapper)
            {
                _chatParticipantRepository = chatParticipantRepository;
                _mapper = mapper;
            }

            public async Task<List<ChatInfoModel>> Handle(GetListChatUserByTopicQuery query, CancellationToken cancellationToken)
            {
                var chatInfos = await _chatParticipantRepository.Get(
                        filter: cp => cp.UserId == query.UserId 
                                   && cp.DeleteDate == null
                                   && cp.ChatInfo.DeleteDate == null
                                   && (query.Topic == null || cp.ChatInfo.Topic == query.Topic)
                                   && (string.IsNullOrEmpty(query.Keyword) || cp.ChatInfo.Title.Contains(query.Keyword)),
                        orderBy: cp => cp.OrderByDescending(c => c.Id))
                    .Select(cp => cp.ChatInfo)
                    //.Distinct()
                    .OrderByDescending(c => c.Id)
                    .ProjectTo<ChatInfoModel>(_mapper.ConfigurationProvider)
                    .ToListAsync(cancellationToken);

                return chatInfos;
            }
        }
    }
} 