using FluentValidation.Results;
using AiQc.Core.Messaging;
using AiQc.Core.Queries;

namespace AiQc.Core.Mediator;

public interface IMediatorHandler
{
    Task<TResponse> Send<TResponse>(IQuery<TResponse> request, CancellationToken cancellationToken = default(CancellationToken));

    Task PublishEvent<T>(T @event) where T : Event;

    Task PublishEvent<T>(T @event, PublishStrategy strategy, CancellationToken cancellationToken) where T : Event;

    Task<ValidationResult> SendCommand<T>(T command) where T : Command;

    Task<ValidationResult> SendCommandResult<T>(T command, CancellationToken cancellationToken = default) where T : CommandResult;

    Task<Core.Domain.ValidationResult<TResponse>>
        SendCommandWithResult<TResponse>(CommandResult<TResponse> command, CancellationToken cancellationToken = default);
}