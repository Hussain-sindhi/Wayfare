using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Wayfare.Data.Entities;

namespace Wayfare.Data;

public class AppDbContext : IdentityDbContext<IdentityUser>
{
    public const string TravelRequestSequence = "TravelRequestNumbers";
    public const string ExpenseClaimSequence = "ExpenseClaimNumbers";
    public const string TicketSequence = "SupportTicketNumbers";
    private static readonly JsonSerializerOptions AuditJson = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly ICurrentUser? _currentUser;

    public AppDbContext(DbContextOptions<AppDbContext> options, ICurrentUser? currentUser = null)
        : base(options)
    {
        _currentUser = currentUser;
    }

    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<TravelPolicy> TravelPolicies => Set<TravelPolicy>();
    public DbSet<TravelRequest> TravelRequests => Set<TravelRequest>();
    public DbSet<ItinerarySegment> ItinerarySegments => Set<ItinerarySegment>();
    public DbSet<ApprovalStep> ApprovalSteps => Set<ApprovalStep>();
    public DbSet<ExpenseClaim> ExpenseClaims => Set<ExpenseClaim>();
    public DbSet<ExpenseItem> ExpenseItems => Set<ExpenseItem>();
    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
    public DbSet<TicketComment> TicketComments => Set<TicketComment>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<ExchangeRate> ExchangeRates => Set<ExchangeRate>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // All enums stored as strings, all decimals as (18,2) unless overridden below.
        configurationBuilder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(30);
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);   // Identity tables

        // 1. Every FK between OUR entities defaults to NoAction (avoids cycles / multiple cascade paths).
        //    Identity's own tables are untouched because of the namespace filter.
        foreach (var fk in b.Model.GetEntityTypes()
                     .Where(t => t.ClrType.Namespace == typeof(Employee).Namespace)
                     .SelectMany(t => t.GetForeignKeys()))
        {
            fk.DeleteBehavior = DeleteBehavior.NoAction;
        }


        // 2. RowVersion on every auditable entity.
        foreach (var t in b.Model.GetEntityTypes()
                     .Where(t => typeof(AuditableEntity).IsAssignableFrom(t.ClrType)))
        {
            b.Entity(t.ClrType).Property(nameof(AuditableEntity.RowVersion)).IsRowVersion();
        }


        // 3. Department <-> Employee (two relationships, so configure explicitly)
        b.Entity<Department>()
            .HasOne(d => d.HeadEmployee).WithMany()
            .HasForeignKey(d => d.HeadEmployeeId)
            .OnDelete(DeleteBehavior.NoAction);

        b.Entity<Employee>(e =>
        {
            e.HasOne(x => x.Department).WithMany(d => d.Employees)
                .HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Manager).WithMany(x => x.DirectReports)
                .HasForeignKey(x => x.ManagerId).OnDelete(DeleteBehavior.NoAction);

            e.HasIndex(x => x.EmployeeCode).IsUnique();
            e.HasIndex(x => x.Email).IsUnique();
            e.HasIndex(x => x.IdentityUserId);
        });


        // 4. Policy: one policy per (department, grade); DepartmentId null = company-wide.
        //    SQL Server treats NULLs as equal in a unique index, so this also allows only one
        //    company-wide policy per grade. HasFilter(null) stops EF adding an IS NOT NULL filter.
        b.Entity<TravelPolicy>()
            .HasIndex(p => new { p.DepartmentId, p.Grade })
            .IsUnique()
            .HasFilter(null);


        // 5. Unique business numbers
        b.Entity<TravelRequest>().HasIndex(r => r.RequestNumber).IsUnique();
        b.Entity<ExpenseClaim>().HasIndex(c => c.ClaimNumber).IsUnique();
        b.Entity<SupportTicket>().HasIndex(t => t.TicketNumber).IsUnique();

        // 5b. Sequence behind TR-YYYY-NNNNNN request numbers
        b.HasSequence<long>(TravelRequestSequence).StartsAt(1).IncrementsBy(1);

        // 5c. Sequence behind EC-YYYY-NNNNNN claim numbers
        b.HasSequence<long>(ExpenseClaimSequence).StartsAt(1).IncrementsBy(1);

        // 5d. One rate row per currency
        b.Entity<ExchangeRate>(e =>
        {
            e.HasIndex(x => x.Currency).IsUnique();
            e.Property(x => x.RateToBase).HasPrecision(18, 6);
        });


        // 6. Exchange rate precision
        b.Entity<ExpenseItem>().Property(i => i.ExchangeRate).HasPrecision(18, 6);


        // 7. Child rows that should disappear with their parent (everything else is NoAction)
        b.Entity<ItinerarySegment>()
            .HasOne(s => s.TravelRequest).WithMany(r => r.Segments)
            .HasForeignKey(s => s.TravelRequestId).OnDelete(DeleteBehavior.Cascade);

        b.Entity<ExpenseItem>()
            .HasOne(i => i.ExpenseClaim).WithMany(c => c.Items)
            .HasForeignKey(i => i.ExpenseClaimId).OnDelete(DeleteBehavior.Cascade);

        b.Entity<TicketComment>()
            .HasOne(c => c.SupportTicket).WithMany(t => t.Comments)
            .HasForeignKey(c => c.SupportTicketId).OnDelete(DeleteBehavior.Cascade);

        // 7b. Refresh tokens: lookup by hash must be fast and unique
        b.Entity<RefreshToken>(r =>
        {
            r.HasIndex(x => x.TokenHash).IsUnique();
            r.HasIndex(x => x.IdentityUserId);
        });

        // 7c. Sequence behind TK-YYYY-NNNNNN ticket numbers, plus indexes the queue and audit viewer rely on
        b.HasSequence<long>(TicketSequence).StartsAt(1).IncrementsBy(1);
        b.Entity<SupportTicket>().HasIndex(t => t.Status);
        b.Entity<AuditLog>().HasIndex(a => a.Timestamp);


        // 8. Audit log lookups
        b.Entity<AuditLog>().HasIndex(a => new { a.EntityName, a.EntityId });
    }


    // Sync saves would skip auditing, so block them.
    public override int SaveChanges(bool acceptAllChangesOnSuccess) =>
        throw new NotSupportedException("Use SaveChangesAsync so stamping and auditing always run.");

    public override async Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var userId = _currentUser?.UserId ?? "system";
        var pending = new List<PendingAudit>();

        foreach (var entry in ChangeTracker.Entries<AuditableEntity>().ToList())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
                entry.Entity.CreatedBy = userId;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;
                entry.Property(x => x.CreatedAt).IsModified = false;
                entry.Property(x => x.CreatedBy).IsModified = false;
            }
            else if (entry.State != EntityState.Deleted)
            {
                continue;
            }

            var audit = BuildAudit(entry);
            if (audit is not null) pending.Add(audit);
        }

        if (pending.Count == 0)
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);

        // Audit rows are written after the main save (new entities only get their Id then),
        // inside one transaction so either everything or nothing is saved.
        var tx = Database.CurrentTransaction is null
            ? await Database.BeginTransactionAsync(cancellationToken)
            : null;
        try
        {
            var result = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);

            foreach (var p in pending)
            {
                AuditLogs.Add(new AuditLog
                {
                    EntityName = p.EntityName,
                    EntityId = p.Entity.Id,
                    Action = p.Action,
                    OldValues = p.OldValues,
                    NewValues = p.NewValues,
                    UserId = userId,
                    Timestamp = now
                });
            }

            await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);

            if (tx is not null) await tx.CommitAsync(cancellationToken);
            return result;
        }
        finally
        {
            if (tx is not null) await tx.DisposeAsync();
        }
    }

    private static PendingAudit? BuildAudit(Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry<AuditableEntity> entry)
    {
        var oldValues = new Dictionary<string, object?>();
        var newValues = new Dictionary<string, object?>();
        var skip = new[] { nameof(AuditableEntity.RowVersion), nameof(AuditableEntity.UpdatedAt) };

        foreach (var p in entry.Properties)
        {
            var name = p.Metadata.Name;
            if (skip.Contains(name)) continue;

            switch (entry.State)
            {
                case EntityState.Added:
                    newValues[name] = p.CurrentValue;
                    break;
                case EntityState.Deleted:
                    oldValues[name] = p.OriginalValue;
                    break;
                case EntityState.Modified when p.IsModified:
                    oldValues[name] = p.OriginalValue;
                    newValues[name] = p.CurrentValue;
                    break;
            }
        }

        if (entry.State == EntityState.Modified && newValues.Count == 0) return null;

        return new PendingAudit(
            entry.Entity.GetType().Name,
            entry.State.ToString(),
            oldValues.Count == 0 ? null : JsonSerializer.Serialize(oldValues, AuditJson),
            newValues.Count == 0 ? null : JsonSerializer.Serialize(newValues, AuditJson),
            entry.Entity);
    }

    private sealed record PendingAudit(
        string EntityName, string Action, string? OldValues, string? NewValues, AuditableEntity Entity);
}