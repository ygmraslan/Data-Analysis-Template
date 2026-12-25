using DataAnalysis.Domain.Entities.Reporting;
using Microsoft.EntityFrameworkCore;

namespace DataAnalysis.Persistence.Context;

/// <summary>
/// Raporlama tablolarının (Karlılık Raporu ve sonraki raporlar) EF yapılandırması.
/// AppDbContext büyümesin diye ayrı tutulur.
/// </summary>
internal static class ReportingModelConfiguration
{
    public static void Apply(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ReportDataSource>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(50).IsRequired();
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.ConnectionName).HasMaxLength(100).IsRequired();
            e.Property(x => x.TableName).HasMaxLength(200).IsRequired();
            e.HasIndex(x => x.Code).IsUnique();
        });

        modelBuilder.Entity<ReportField>(e =>
        {
            e.Property(x => x.ColumnName).HasMaxLength(128).IsRequired();
            e.Property(x => x.DisplayName).HasMaxLength(100).IsRequired();
            e.Property(x => x.FilterGroup).HasMaxLength(50);
            e.HasIndex(x => new { x.DataSourceId, x.ColumnName }).IsUnique();

            e.HasOne(x => x.DataSource)
                .WithMany(x => x.Fields)
                .HasForeignKey(x => x.DataSourceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Measure>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(50).IsRequired();
            e.HasIndex(x => new { x.DataSourceId, x.Code }).IsUnique();

            e.HasOne(x => x.DataSource)
                .WithMany(x => x.Measures)
                .HasForeignKey(x => x.DataSourceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<MeasureVersion>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Description).HasMaxLength(1000);
            e.Property(x => x.Expression).HasMaxLength(2000);
            e.Property(x => x.ConditionJson).HasColumnType("jsonb");
            e.Property(x => x.ColorRuleJson).HasColumnType("jsonb");
            e.Property(x => x.ChangeNote).HasMaxLength(500);
            e.HasIndex(x => new { x.MeasureId, x.VersionNo }).IsUnique();

            e.HasOne(x => x.Measure)
                .WithMany(x => x.Versions)
                .HasForeignKey(x => x.MeasureId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Field)
                .WithMany()
                .HasForeignKey(x => x.FieldId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.CreatedByUser)
                .WithMany()
                .HasForeignKey(x => x.CreatedBy)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.PublishedByUser)
                .WithMany()
                .HasForeignKey(x => x.PublishedBy)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ReportDefinition>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(50).IsRequired();
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.HasIndex(x => x.Code).IsUnique();

            e.HasOne(x => x.DataSource)
                .WithMany()
                .HasForeignKey(x => x.DataSourceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ReportMeasure>(e =>
        {
            e.HasIndex(x => new { x.ReportDefinitionId, x.MeasureId }).IsUnique();

            e.HasOne(x => x.ReportDefinition)
                .WithMany(x => x.Measures)
                .HasForeignKey(x => x.ReportDefinitionId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Measure)
                .WithMany()
                .HasForeignKey(x => x.MeasureId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ReportFilter>(e =>
        {
            e.HasIndex(x => new { x.ReportDefinitionId, x.FieldId }).IsUnique();

            e.HasOne(x => x.ReportDefinition)
                .WithMany(x => x.Filters)
                .HasForeignKey(x => x.ReportDefinitionId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Field)
                .WithMany()
                .HasForeignKey(x => x.FieldId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ReportResultCache>(e =>
        {
            e.Property(x => x.RequestHash).HasMaxLength(64).IsFixedLength().IsRequired();
            e.Property(x => x.RequestJson).HasColumnType("jsonb").IsRequired();
            e.Property(x => x.ResultJson).HasColumnType("jsonb").IsRequired();
            e.HasIndex(x => x.RequestHash).IsUnique();

            // Eski veri tarihli sonuçların temizliği bu indeksle yapılır.
            e.HasIndex(x => x.DataDate);

            e.HasOne(x => x.ReportDefinition)
                .WithMany()
                .HasForeignKey(x => x.ReportDefinitionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ReportSavedView>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.StateJson).HasColumnType("jsonb").IsRequired();

            e.HasIndex(x => new { x.ReportDefinitionId, x.CreatedBy, x.Name })
                .HasFilter("\"IsDeleted\" = false")
                .IsUnique();

            e.HasOne(x => x.ReportDefinition)
                .WithMany()
                .HasForeignKey(x => x.ReportDefinitionId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.CreatedByUser)
                .WithMany()
                .HasForeignKey(x => x.CreatedBy)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasQueryFilter(x => !x.IsDeleted);
        });
    }
}
