using FluentValidation;
using MediatR;
using AiQc.Domain.Interfaces;
using AiQc.Core.Messaging;
using ValidationResult = AiQc.Core.Domain.ValidationResult;

namespace AiQc.Application.Commands.Topics;

public class DeleteTopicCommand : CommandResult
{
    public DeleteTopicCommand(Guid id)
    {
        Id = id;
    }

    public Guid Id { get; set; }
}

public class DeleteTopicCommandValidation : AbstractValidator<DeleteTopicCommand>
{
    public DeleteTopicCommandValidation()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("Id is required");
    }
}

internal class DeleteTopicCommandHandler : CommandHandler, IRequestHandler<DeleteTopicCommand, ValidationResult>
{
    private readonly ITopicRepository _repository;

    public DeleteTopicCommandHandler(ITopicRepository repository)
    {
        _repository = repository;
    }

    public async Task<ValidationResult> Handle(DeleteTopicCommand request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var topic = await _repository.GetById(request.Id);
        if (topic is null)
        {
            request.Errors($"Topic '{request.Id}' does not exist");
            return request.ValidationResult;
        }

        _repository.Remove(topic);

        if (!await _repository.UnitOfWork.Commit())
            request.Errors("Could not remove topic.");

        return request.ValidationResult;
    }
}
