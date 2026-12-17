using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AiQc.Domain.Models.Configurations;

public class TopicConfiguration : IEntityTypeConfiguration<Topic>
{
    public void Configure(EntityTypeBuilder<Topic> entity)
    {
        entity.ToTable("Topic");
        entity.HasKey(e => e.Id);

        entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
        entity.Property(e => e.Name).HasMaxLength(255).IsRequired();
        entity.Property(e => e.Description).HasMaxLength(1000);

        entity.Property(e => e.CreatedDate).HasDefaultValueSql("(getdate())");

        entity.HasIndex(e => e.Name).IsUnique();
    }
}
