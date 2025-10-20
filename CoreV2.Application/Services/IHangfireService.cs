using System.Linq.Expressions;

namespace CoreV2.Application.Services
{
    public interface IHangfireService
    {
        void EnqueueJob<T>(Expression<Action<T>> methodCall);
        void ScheduleJob<T>(Expression<Action<T>> methodCall, TimeSpan delay);
    }
}

