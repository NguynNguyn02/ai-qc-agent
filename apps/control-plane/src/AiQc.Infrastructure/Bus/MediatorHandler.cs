using FluentValidation.Results;
using MediatR;
using AiQc.Core.Events;
using AiQc.Core.Mediator;
using AiQc.Core.Messaging;
using AiQc.Core.Queries;

namespace AiQc.Infrastructure.Bus;

public sealed class MediatorHandler : Core.Mediator.IMediatorHandler
{
    private readonly IMediator _mediator;
    private readonly IEventStore _eventStore;
    protected readonly Publisher _publisher;

    public MediatorHandler(IEventStore eventStore, IMediator mediator, Publisher publisher)
    {
        _eventStore = eventStore;
        _mediator = mediator;
        _publisher = publisher;
    }

    public async Task PublishEvent<T>(T @event) where T : Event
    {
        if (!@event.MessageType.Equals("DomainNotification"))
            _eventStore?.Save(@event);
        _ = _mediator.Publish(@event);
    }

    public async Task PublishEvent<T>(T @event, PublishStrategy strategy, CancellationToken cancellationToken) where T : Event
    {
        // if (!@event.MessageType.Equals("DomainNotification"))
        //     _eventStore?.Save(@event);

        _ = _publisher.Publish(@event, strategy);
    }

    public async Task<TResponse> Send<TQuery, TResponse>(TQuery query) where TQuery : IQuery<TResponse>
    {
        return await _mediator.Send(query);
        //throw new NotImplementedException();
    }

    public async Task<TResponse> Send<TResponse>(IQuery<TResponse> request, CancellationToken cancellationToken = default)
    {
        return await _mediator.Send(request);
    }

    public async Task<ValidationResult> SendCommand<T>(T command) where T : Command
    {
        return await _mediator.Send(command);
    }

    public async Task<ValidationResult> SendCommandResult<T>(T command, CancellationToken cancellationToken = default) where T : CommandResult
    {
        return await _mediator.Send(command, cancellationToken);
    }

    public async Task<Core.Domain.ValidationResult<TResponse>>
        SendCommandWithResult<TResponse>(CommandResult<TResponse> command, CancellationToken cancellationToken = default)
    {
        return await _mediator.Send(command, cancellationToken);
    }
}