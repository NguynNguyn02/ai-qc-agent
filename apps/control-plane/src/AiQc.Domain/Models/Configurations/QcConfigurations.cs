using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using AiQc.Domain.Models.Qc;

namespace AiQc.Domain.Models.Configurations;

public class QcProjectConfiguration : IEntityTypeConfiguration<QcProject>
{
    public void Configure(EntityTypeBuilder<QcProject> e)
    {
        e.ToTable("QcProject");
        e.HasKey(x => x.Id);
        e.Property(x => x.TenantId).HasMaxLength(64).IsRequired();
        e.Property(x => x.Name).HasMaxLength(255).IsRequired();
        e.Property(x => x.Description).HasMaxLength(1000);
        e.HasIndex(x => new { x.TenantId, x.Name }).IsUnique();
    }
}

public class QcEnvironmentConfiguration : IEntityTypeConfiguration<QcEnvironment>
{
    public void Configure(EntityTypeBuilder<QcEnvironment> e)
    {
        e.ToTable("QcEnvironment");
        e.HasKey(x => x.Id);
        e.Property(x => x.Name).HasMaxLength(100).IsRequired();
        e.Property(x => x.BaseUrl).HasMaxLength(500).IsRequired();
        e.Property(x => x.AllowedHosts).HasMaxLength(1000).IsRequired();
        e.Property(x => x.PolicyVersion).HasMaxLength(50).IsRequired();
        e.Property(x => x.SecretRef).HasMaxLength(255);
        e.HasIndex(x => new { x.ProjectId, x.Name }).IsUnique();
        e.HasOne<QcProject>().WithMany().HasForeignKey(x => x.ProjectId);
    }
}

public class TestRunConfiguration : IEntityTypeConfiguration<TestRun>
{
    public void Configure(EntityTypeBuilder<TestRun> e)
    {
        e.ToTable("TestRun");
        e.HasKey(x => x.Id);
        e.Property(x => x.JourneyId).HasMaxLength(64).IsRequired();
        e.Property(x => x.Purpose).HasMaxLength(32).IsRequired();
        e.Property(x => x.Build).HasMaxLength(100);
        e.Property(x => x.Status).HasMaxLength(20).IsRequired();
        e.Property(x => x.Verdict).HasMaxLength(20);
        e.Property(x => x.JourneySha256).HasMaxLength(64).IsRequired();
        e.Property(x => x.OracleSha256).HasMaxLength(64).IsRequired();
        e.Property(x => x.FixtureSha256).HasMaxLength(64).IsRequired();
        e.Property(x => x.IdempotencyKey).HasMaxLength(100);
        e.HasIndex(x => new { x.ProjectId, x.IdempotencyKey }).IsUnique().HasFilter("[IdempotencyKey] IS NOT NULL");
        e.HasOne<QcProject>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.NoAction);
        e.HasOne<QcEnvironment>().WithMany().HasForeignKey(x => x.EnvironmentId).OnDelete(DeleteBehavior.NoAction);
        e.HasMany(x => x.Attempts).WithOne().HasForeignKey(x => x.RunId);
    }
}

public class TestAttemptConfiguration : IEntityTypeConfiguration<TestAttempt>
{
    public void Configure(EntityTypeBuilder<TestAttempt> e)
    {
        e.ToTable("TestAttempt");
        e.HasKey(x => x.Id);
        e.Property(x => x.Status).HasMaxLength(20).IsRequired();
        e.Property(x => x.Verdict).HasMaxLength(20);
        e.Property(x => x.Error).HasMaxLength(2000);
        e.HasIndex(x => new { x.RunId, x.AttemptNo }).IsUnique();
        e.HasMany(x => x.Evidence).WithOne().HasForeignKey(x => x.AttemptId);
    }
}

public class EvidenceConfiguration : IEntityTypeConfiguration<Evidence>
{
    public void Configure(EntityTypeBuilder<Evidence> e)
    {
        e.ToTable("Evidence");
        e.HasKey(x => x.Id);
        e.Property(x => x.Name).HasMaxLength(200).IsRequired();
        e.Property(x => x.CaseId).HasMaxLength(64);
        e.Property(x => x.ObjectKey).HasMaxLength(500).IsRequired();
        e.Property(x => x.Sha256).HasMaxLength(64).IsRequired();
        e.Property(x => x.ContentType).HasMaxLength(100).IsRequired();
        e.Property(x => x.Redaction).HasMaxLength(50).IsRequired();
        e.HasIndex(x => x.ObjectKey).IsUnique();
    }
}

public class QcAuditEventConfiguration : IEntityTypeConfiguration<QcAuditEvent>
{
    public void Configure(EntityTypeBuilder<QcAuditEvent> e)
    {
        e.ToTable("QcAuditEvent");
        e.HasKey(x => x.Id);
        e.Property(x => x.Actor).HasMaxLength(255).IsRequired();
        e.Property(x => x.Action).HasMaxLength(100).IsRequired();
        e.Property(x => x.Resource).HasMaxLength(255).IsRequired();
        e.Property(x => x.CorrelationId).HasMaxLength(100);
        e.Property(x => x.Detail).HasMaxLength(2000);
    }
}

public class ModelInvocationAuditConfiguration : IEntityTypeConfiguration<ModelInvocationAudit>
{
    public void Configure(EntityTypeBuilder<ModelInvocationAudit> e)
    {
        e.ToTable("ModelInvocationAudit");
        e.HasKey(x => x.Id);
        e.Property(x => x.RequestId).HasMaxLength(100).IsRequired();
        e.Property(x => x.TaskType).HasMaxLength(50).IsRequired();
        e.Property(x => x.Provider).HasMaxLength(50).IsRequired();
        e.Property(x => x.Model).HasMaxLength(100);
        e.Property(x => x.Status).HasMaxLength(30).IsRequired();
    }
}
