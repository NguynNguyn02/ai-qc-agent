using Microsoft.EntityFrameworkCore;
using AiQc.Domain.Interfaces.Qc;
using AiQc.Domain.Models.Qc;
using AiQc.Infrastructure.Context;

namespace AiQc.Infrastructure.Repository.Qc;

internal class QcProjectRepository(AppDbContext context) : BaseRepository<QcProject>(context), IQcProjectRepository
{
    public Task<bool> NameIsExist(string tenantId, string name) =>
        _dbSet.AnyAsync(x => x.TenantId == tenantId && x.Name == name);
}

internal class QcEnvironmentRepository(AppDbContext context) : BaseRepository<QcEnvironment>(context), IQcEnvironmentRepository
{
    public async Task<IReadOnlyList<QcEnvironment>> GetByProject(Guid projectId) =>
        await _dbSet.Where(x => x.ProjectId == projectId).OrderBy(x => x.Name).ToListAsync();

    public Task<QcEnvironment?> GetByName(Guid projectId, string name) =>
        _dbSet.FirstOrDefaultAsync(x => x.ProjectId == projectId && x.Name == name);
}

internal class TestRunRepository(AppDbContext context) : BaseRepository<TestRun>(context), ITestRunRepository
{
    public Task<TestRun?> GetWithAttempts(Guid id) =>
        _dbSet.Include(x => x.Attempts).ThenInclude(a => a.Evidence).AsSplitQuery().FirstOrDefaultAsync(x => x.Id == id);

    public Task<TestRun?> GetByIdempotencyKey(Guid projectId, string key) =>
        _dbSet.FirstOrDefaultAsync(x => x.ProjectId == projectId && x.IdempotencyKey == key);

    public async Task<IReadOnlyList<TestRun>> GetRecent(Guid? projectId, int take) =>
        await _dbSet.Where(x => projectId == null || x.ProjectId == projectId)
            .OrderByDescending(x => x.CreatedDate).Take(take).ToListAsync();

    public Task<TestAttempt?> GetAttempt(Guid attemptId) =>
        _dbContext.Set<TestAttempt>().FirstOrDefaultAsync(x => x.Id == attemptId);

    // DbContext của base tắt AutoDetectChanges, nên thêm/sửa entity con phải gọi tường minh.
    public void AddAttempt(TestAttempt attempt) => _dbContext.Set<TestAttempt>().Add(attempt);
    public void UpdateAttempt(TestAttempt attempt) => _dbContext.Entry(attempt).State = EntityState.Modified;
    public new void Update(TestRun run) => _dbContext.Entry(run).State = EntityState.Modified;
    public void AddEvidence(Evidence evidence) => _dbContext.Set<Evidence>().Add(evidence);

    public Task<Evidence?> GetEvidence(Guid evidenceId) =>
        _dbContext.Set<Evidence>().FirstOrDefaultAsync(x => x.Id == evidenceId);
}

internal class QcAuditRepository(AppDbContext context) : BaseRepository<QcAuditEvent>(context), IQcAuditRepository
{
    public async Task<IReadOnlyList<QcAuditEvent>> GetRecent(int take) =>
        await _dbSet.OrderByDescending(x => x.At).Take(take).ToListAsync();
}
