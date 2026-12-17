using AiQc.Core.Data;
using AiQc.Domain.Models.Qc;

namespace AiQc.Domain.Interfaces.Qc;

public interface IQcProjectRepository : IRepository<QcProject>
{
    Task<bool> NameIsExist(string tenantId, string name);
}

public interface IQcEnvironmentRepository : IRepository<QcEnvironment>
{
    Task<IReadOnlyList<QcEnvironment>> GetByProject(Guid projectId);
    Task<QcEnvironment?> GetByName(Guid projectId, string name);
}

public interface ITestRunRepository : IRepository<TestRun>
{
    Task<TestRun?> GetWithAttempts(Guid id);
    Task<TestRun?> GetByIdempotencyKey(Guid projectId, string key);
    Task<IReadOnlyList<TestRun>> GetRecent(Guid? projectId, int take);
    Task<TestAttempt?> GetAttempt(Guid attemptId);
    void AddAttempt(TestAttempt attempt);
    void UpdateAttempt(TestAttempt attempt);
    void AddEvidence(Evidence evidence);
    Task<Evidence?> GetEvidence(Guid evidenceId);
}

public interface IQcAuditRepository : IRepository<QcAuditEvent>
{
    Task<IReadOnlyList<QcAuditEvent>> GetRecent(int take);
}
