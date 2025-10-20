using AutoMapper;
using AutoMapper.QueryableExtensions;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CoreV2.Application.Features.ChatBot.Queries
{
    public class GetChatHistoryQuery : BaseFields, IRequest<List<ChatHistoryModel>>
    {
        public int? Topic { get; set; } // Lấy 1 chat mới nhất cho mỗi topic

        public class GetChatHistoryQueryHandler : IRequestHandler<GetChatHistoryQuery, List<ChatHistoryModel>>
        {
            private readonly IChatParticipantRepository _chatParticipantRepository;
            private readonly IChatMessageRepository _chatMessageRepository;
            private readonly IMapper _mapper;

            public GetChatHistoryQueryHandler(
                IChatParticipantRepository chatParticipantRepository,
                IChatMessageRepository chatMessageRepository,
                IMapper mapper)
            {
                _chatParticipantRepository = chatParticipantRepository;
                _chatMessageRepository = chatMessageRepository;
                _mapper = mapper;
            }

            public async Task<List<ChatHistoryModel>> Handle(GetChatHistoryQuery query, CancellationToken cancellationToken)
            {
                // Lấy tất cả các chat mà user tham gia
                var userChats = await _chatParticipantRepository.Get(
                        filter: cp => cp.UserId == query.UserId
                                   && cp.DeleteDate == null
                                   && cp.ChatInfo.DeleteDate == null
                                   && (query.Topic == null || cp.ChatInfo.Topic == query.Topic))
                    .Select(cp => cp.ChatInfo)
                    .Distinct()
                    .ToListAsync(cancellationToken);

                if (!userChats.Any())
                    return new List<ChatHistoryModel>();

                // Lấy tất cả chat IDs
                var chatIds = userChats.Select(c => c.Id).ToList();

                // Lấy last message cho tất cả chats trong 1 query duy nhất
                var lastMessages = await _chatMessageRepository.Get(
                        filter: cm => chatIds.Contains(cm.ChatInfoId) && cm.DeleteDate == null)
                    .GroupBy(cm => cm.ChatInfoId)
                    .Select(g => new
                    {
                        ChatInfoId = g.Key,
                        LastMessage = g.OrderByDescending(x => x.CreateDate).FirstOrDefault()
                    })
                    .ToListAsync(cancellationToken);

                // Tạo dictionary để lookup nhanh
                var lastMessageDict = lastMessages.ToDictionary(
                    lm => lm.ChatInfoId, 
                    lm => lm.LastMessage);

                // Tạo chat histories
                var chatHistories = userChats.Select(chatInfo =>
                {
                    lastMessageDict.TryGetValue(chatInfo.Id, out var lastMessage);
                    
                    return new ChatHistoryModel
                    {
                        Id = chatInfo.Id,
                        Code = chatInfo.Code,
                        Title = chatInfo.Title,
                        AvatarRoomChat = chatInfo.AvatarRoomChat,
                        Type = chatInfo.Type,
                        Topic = chatInfo.Topic,
                        Status = chatInfo.Status,
                        CreateDate = chatInfo.CreateDate,
                        UpdateDate = chatInfo.UpdateDate,
                    };
                }).ToList();

                // Group theo topic và lấy chat mới nhất cho mỗi topic
                var latestChatsByTopic = chatHistories
                    .GroupBy(ch => ch.Topic ?? -1) // Group theo topic, dùng -1 cho null topic
                    .Select(group => group
                        .OrderByDescending(ch => ch.LastMessageInfo?.CreateDate ?? ch.CreateDate)
                        .First()) // Lấy chat mới nhất trong mỗi group
                    .OrderByDescending(ch => ch.LastMessageInfo?.CreateDate ?? ch.CreateDate)
                    .ToList();

                return latestChatsByTopic;
            }
        }
    }
}
