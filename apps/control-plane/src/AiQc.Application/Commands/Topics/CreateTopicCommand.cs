using FluentValidation;
using MediatR;
using AiQc.Domain.Interfaces;
using AiQc.Domain.Models;
using AiQc.Core.Context;
using AiQc.Core.Domain;
using AiQc.Core.Messaging;

namespace AiQc.Application.Commands.Topics;

public class CreateTopicCommand : CommandResult<Topic>
{
    public CreateTopicCommand(string name, string? description, int displayOrder)
    {
        Name = name;
        Description = description;
        DisplayOrder = displayOrder;
    }

    public string Name { get; set; }
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
}

public class CreateTopicCommandValidation : AbstractValidator<CreateTopicCommand>
{
    public CreateTopicCommandValidation(ITopicRepository repository)
    {
        RuleFor(c => c.Name)
            .NotEmpty()
            .WithMessage("Name is required")
            .MaximumLength(255)
            .MustAsync(async (name, _) => !await repository.NameIsExist(name))
            .WithMessage(c => $"Topic '{c.Name}' already exists");
    }
}

internal class CreateTopicCommandHandler : CommandHandler, IRequestHandler<CreateTopicCommand, ValidationResult<Topic>>
{
    private readonly ITopicRepository _repository;
    private readonly IContextUser _contextUser;

    public CreateTopicCommandHandler(ITopicRepository repository, IContextUser contextUser)
    {
        _repository = repository;
        _contextUser = contextUser;
    }

    public async Task<ValidationResult<Topic>> Handle(CreateTopicCommand request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var topic = new Topic
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Description = request.Description,
            DisplayOrder = request.DisplayOrder,
        };
        topic.SetCreated(_contextUser.IsAutenticated() ? _contextUser.GetUserId() : null);

        _repository.Add(topic);

        await Commit(_repository.UnitOfWork);

        request.SetDataResult(topic);

        return request.ValidationResult;
    }
}
