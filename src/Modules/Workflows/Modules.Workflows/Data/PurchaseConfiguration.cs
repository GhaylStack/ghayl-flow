using GhaylFlow.Modules.Workflows.Domain;
using Microsoft.EntityFrameworkCore;

namespace GhaylFlow.Modules.Workflows.Data;

internal static class PurchaseConfiguration
{
    internal static void Configure(ModelBuilder modelBuilder)
    {
        var records = modelBuilder.Entity<Purchase>();
        records.Ignore(x => x.DomainEvents);
        records.HasIndex(x => new { x.TenantId, x.RequesterId, x.SubmissionKey }).IsUnique();
        records.HasIndex(x => new { x.TenantId, x.RequestId }).IsUnique();
        records.HasOne<WorkflowRequest>().WithMany().HasForeignKey(x => new { x.TenantId, x.RequestId })
            .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        records.Property(x => x.Amount).HasPrecision(15, 3);
        records.Property(x => x.Currency).HasMaxLength(3);
    }
}
