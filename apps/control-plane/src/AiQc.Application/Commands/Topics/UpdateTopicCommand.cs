using FluentValidation;
using MediatR;
using AiQc.Domain.Interfaces;
using AiQc.Core.Context;
using AiQc.Core.Messaging;
using ValidationResult = AiQc.Core.Domain.ValidationResult;

namespace AiQc.Application.Commands.Topics;

public class UpdateTopicCommand : CommandResult
{
    public UpdateTopicCommand(Guid id, string name, string? description, int displayOrder)
    {
        Id = id;
        Name = name;
        Description = description;
        DisplayOrder = displayOrder;
    }

    public Guid Id { get; set; }
    public string Name { get; set; }
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
}

public class UpdateTopicCommandValidation : AbstractValidator<UpdateTopicCommand>
{
    public UpdateTopicCommandValidation(ITopicRepository repository)
    {
        RuleFor(c => c.Id).NotEmpty();
        RuleFor(c => c.Name)
            .NotEmpty()
            .WithMessage("Name is required")
            .MaximumLength(255)
            .MustAsync(async (c, name, _) => !await repository.NameIsExist(name, c.Id))
            .WithMessage(c => $"Topic '{c.Name}' already exists");
    }
}

internal class UpdateTopicCommandHandler : CommandHandler, IRequestHandler<UpdateTopicCommand, ValidationResult>
{
    private readonly ITopicRepository _repository;
    private readonly IContextUser _contextUser;

    public UpdateTopicCommandHandler(ITopicRepository repository, IContextUser contextUser)
    {
        _repository = repository;
        _contextUser = contextUser;
    }

    public async Task<ValidationResult> Handle(UpdateTopicCommand request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var topic = await _repository.GetById(request.Id);
        if (topic is null)
        {
            request.Errors($"Topic '{request.Id}' does not exist");
            return request.ValidationResult;
        }

        topic.Name = request.Name;
        topic.Description = request.Description;
        topic.DisplayOrder = request.DisplayOrder;
        topic.SetModified(_contextUser.IsAutenticated() ? _contextUser.GetUserId() : null);

        _repository.Update(topic);

        await Commit(_repository.UnitOfWork);

        return request.ValidationResult;
    }
}
