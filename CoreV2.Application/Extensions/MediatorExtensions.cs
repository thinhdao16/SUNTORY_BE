using CoreV2.Application.Bridges;
using Hangfire;
using MediatR;

namespace CoreV2.Application.Extensions
{
    public static class MediatorExtensions
    {
        public static void Enqueue<T>(this IMediator mediator, string jobName, IRequest<T> request)
        {
            var client = new BackgroundJobClient();
            client.Enqueue<MediatorHangfireBridge>(bridge => bridge.Send(jobName, request));
        }

        public static void Enqueue<T>(this IMediator mediator, string jobName, string queueName, IRequest<T> request)
        {
            var client = new BackgroundJobClient();
            client.Enqueue<MediatorHangfireBridge>(bridge => bridge.Send(jobName, queueName, request));
        }

        public static void Enqueue<T>(this IMediator mediator, IRequest<T> request)
        {
            var client = new BackgroundJobClient();
            client.Enqueue<MediatorHangfireBridge>(bridge => bridge.Send(request));
        }
    }
}

