using AutoMapper;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Application.Services;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Chat;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using CoreV2.Application.Helpers;
using CoreV2.Domain.Models.Common;

namespace CoreV2.Application.Features.ChatBot.Commands
{
    public class TestMessageCommand : BaseFields, IRequest<object?>
    {
        [Required]
        public string ChatCode { get; set; } = string.Empty;

        [Required]
        public string MessageText { get; set; } = string.Empty;

        public class TestMessageCommandHandler : IRequestHandler<TestMessageCommand, object?>
        {
            private readonly IChatNotificationService _chatNotificationService;

            public TestMessageCommandHandler(
                IChatNotificationService chatNotificationService)
            {
                _chatNotificationService = chatNotificationService;
            }

            public async Task<object?> Handle(TestMessageCommand request, CancellationToken cancellationToken)
            {
                var messageModel = new
                {
                    UserId = request.UserId,
                    MessageText = request.MessageText,
                };

                await _chatNotificationService.SendMessageAsync(request.ChatCode, messageModel, cancellationToken);

                return messageModel;
            }
        }
    }

    public class TestMessageStreamCommand : BaseFields, IRequest<object?>
    {
        [Required]
        public string ChatCode { get; set; } = string.Empty;

        [Required]
        public string MessageText { get; set; } = string.Empty;

        [Range(1, 100)]
        public int ChunkSize { get; set; } = 10;

        [Range(10, 1000)]
        public int DelayMs { get; set; } = 50;

        public class TestMessageStreamCommandHandler : IRequestHandler<TestMessageStreamCommand, object?>
        {
            private readonly IChatNotificationService _chatNotificationService;

            public TestMessageStreamCommandHandler(
                IChatNotificationService chatNotificationService)
            {
                _chatNotificationService = chatNotificationService;
            }

            public async Task<object?> Handle(TestMessageStreamCommand request, CancellationToken cancellationToken)
            {
                var messageModel = new
                {
                    UserId = request.UserId,
                    MessageText = request.MessageText,
                    ChunkSize = request.ChunkSize,
                    DelayMs = request.DelayMs,
                    StreamStarted = DateTime.UtcNow
                };

                // Tạo async enumerable để stream message
                var messageStream = CreateMessageStream(request.MessageText, request.ChunkSize, request.DelayMs, cancellationToken);

                // Gửi stream
                await _chatNotificationService.SendMessageStreamAsync(request.ChatCode, messageStream, cancellationToken);

                return messageModel;
            }

            private async IAsyncEnumerable<string> CreateMessageStream(string message, int chunkSize, int delayMs, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
            {
                // Chia message thành các chunks
                for (int i = 0; i < message.Length; i += chunkSize)
                {
                    if (cancellationToken.IsCancellationRequested)
                        yield break;

                    var chunk = message.Substring(i, Math.Min(chunkSize, message.Length - i));
                    yield return chunk;

                    // Thêm delay để mô phỏng việc generate text từ AI
                    if (delayMs > 0)
                        await Task.Delay(delayMs, cancellationToken);
                }
            }
        }
    }
} 