using FluentValidation;
using MediatR;
using AiQc.Core.Context;
using AiQc.Core.Domain;
using AiQc.Core.Messaging;
using AiQc.Domain.Interfaces.Qc;
using AiQc.Domain.Models.Qc;

namespace AiQc.Application.Commands.Qc;

public class CreateQcProjectCommand(string name, string? description) : CommandResult<QcProject>
{
    public string Name { get; set; } = name;
    public string? Description { get; set; } = description;
}

public class CreateQcProjectCommandValidation : AbstractValidator<CreateQcProjectCommand>
{
    public CreateQcProjectCommandValidation(IQcProjectRepository repo)
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(255)
            .MustAsync(async (name, _) => !await repo.NameIsExist("local", name))
            .WithMessage(c => $"Project '{c.Name}' đã tồn tại");
    }
}

internal class CreateQcProjectCommandHandler(IQcProjectRepository repo, IQcAuditRepository audit, IContextUser user)
    : CommandHandler, IRequestHandler<CreateQcProjectCommand, ValidationResult<QcProject>>
{
    public async Task<ValidationResult<QcProject>> Handle(CreateQcProjectCommand request, CancellationToken ct)
    {
        var p = new QcProject { Name = request.Name, Description = request.Description };
        p.SetCreated(user.IsAutenticated() ? user.GetUserId() : null);
        repo.Add(p);
        audit.Add(QcAudit.Of(user, "project.create", $"project/{p.Id}"));
        await Commit(repo.UnitOfWork);
        request.SetDataResult(p);
        return request.ValidationResult;
    }
}

public class CreateQcEnvironmentCommand : CommandResult<QcEnvironment>
{
    public Guid ProjectId { get; set; }
    public string Name { get; set; } = null!;
    public string BaseUrl { get; set; } = null!;
    public string[] AllowedHosts { get; set; } = [];
    public bool AllowWrite { get; set; }
    public string? SecretRef { get; set; }
}

public class CreateQcEnvironmentCommandValidation : AbstractValidator<CreateQcEnvironmentCommand>
{
    public CreateQcEnvironmentCommandValidation(IQcProjectRepository projects, IQcEnvironmentRepository envs)
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(100);
        RuleFor(c => c.ProjectId).MustAsync(async (id, _) => await projects.CheckExistById(id)).WithMessage("Project không tồn tại");
        RuleFor(c => c.BaseUrl).Must(u => Uri.TryCreate(u, UriKind.Absolute, out var x) && (x.Scheme == "http" || x.Scheme == "https"))
            .WithMessage("BaseUrl phải là URL http(s) tuyệt đối");
        RuleFor(c => c).Must(c => Uri.TryCreate(c.BaseUrl, UriKind.Absolute, out var x) && c.AllowedHosts.Contains(x.Authority))
            .WithMessage("AllowedHosts phải chứa host:port của BaseUrl");
        RuleFor(c => c).MustAsync(async (c, _) => await envs.GetByName(c.ProjectId, c.Name) is null)
            .WithMessage(c => $"Môi trường '{c.Name}' đã tồn tại");
    }
}

internal class CreateQcEnvironmentCommandHandler(IQcEnvironmentRepository repo, IQcAuditRepository audit, IContextUser user)
    : CommandHandler, IRequestHandler<CreateQcEnvironmentCommand, ValidationResult<QcEnvironment>>
{
    public async Task<ValidationResult<QcEnvironment>> Handle(CreateQcEnvironmentCommand r, CancellationToken ct)
    {
        var env = new QcEnvironment
        {
            ProjectId = r.ProjectId,
            Name = r.Name,
            BaseUrl = r.BaseUrl.TrimEnd('/'),
            AllowedHosts = string.Join(',', r.AllowedHosts.Select(h => h.Trim())),
            AllowWrite = r.AllowWrite,
            SecretRef = r.SecretRef,
        };
        env.SetCreated(user.IsAutenticated() ? user.GetUserId() : null);
        repo.Add(env);
        audit.Add(QcAudit.Of(user, "environment.create", $"environment/{env.Id}"));
        await Commit(repo.UnitOfWork);
        r.SetDataResult(env);
        return r.ValidationResult;
    }
}
