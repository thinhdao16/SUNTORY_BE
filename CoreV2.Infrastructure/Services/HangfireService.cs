using CoreV2.Application.Services;
using Hangfire;
using System.Linq.Expressions;

namespace CoreV2.Infrastructure.Services
{
    public class HangfireService : IHangfireService
    {
        private readonly IBackgroundJobClient _backgroundJobClient;

        public HangfireService(IBackgroundJobClient backgroundJobClient)
        {
            _backgroundJobClient = backgroundJobClient;
        }

        public void EnqueueJob<T>(Expression<Action<T>> methodCall)
        {
            _backgroundJobClient.Enqueue(methodCall);
        }

        public void ScheduleJob<T>(Expression<Action<T>> methodCall, TimeSpan delay)
        {
            _backgroundJobClient.Schedule(methodCall, delay);
        }
    }
}

