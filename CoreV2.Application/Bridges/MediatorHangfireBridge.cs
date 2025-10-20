using Hangfire;
using MediatR;
using System.ComponentModel;

namespace CoreV2.Application.Bridges
{
    public class MediatorHangfireBridge
    {
        private readonly IMediator _mediator;

        public MediatorHangfireBridge(IMediator mediator)
        {
            _mediator = mediator;
        }

        public async Task Send<T>(IRequest<T> command)
        {
            await _mediator.Send(command);
        }

        [DisplayName("{0}")]
        public async Task Send<T>(string jobName, IRequest<T> command)
        {
            await _mediator.Send(command);
        }

        [DisplayName("{0}")]
        [Queue("{1}")]
        public async Task Send<T>(string jobName, string queueName, IRequest<T> command)
        {
            await _mediator.Send(command);
        }
    }
}

