using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Wayfare.Data.Entities;

namespace Wayfare.Data.Repositories
{
    public class ExpenseClaimRepository(AppDbContext db) : IExpenseClaimRepository
    {
        public async Task<long> NextClaimSequenceAsync(CancellationToken ct = default)
        {
            // Plain ADO.NET: SQL Server rejects NEXT VALUE FOR inside EF's derived-table wrapper.
            var connection = db.Database.GetDbConnection();
            await db.Database.OpenConnectionAsync(ct);
            try
            {
                await using var command = connection.CreateCommand();
                command.CommandText = $"SELECT NEXT VALUE FOR {AppDbContext.ExpenseClaimSequence}";
                return Convert.ToInt64(await command.ExecuteScalarAsync(ct));
            }
            finally
            {
                await db.Database.CloseConnectionAsync();
            }
        }

        public async Task AddAsync(ExpenseClaim claim, CancellationToken ct = default) =>
            await db.ExpenseClaims.AddAsync(claim, ct);

        public Task<ExpenseClaim?> GetByIdAsync(int id, CancellationToken ct = default) =>
            db.ExpenseClaims
                .Include(c => c.Items)
                .Include(c => c.ApprovalSteps).ThenInclude(a => a.Approver)
                .Include(c => c.Employee)
                .Include(c => c.TravelRequest)
                .AsSplitQuery()
                .FirstOrDefaultAsync(c => c.Id == id, ct);

        public async Task<(List<ExpenseClaim> Items, int TotalCount)> GetMineAsync(
            int employeeId, ClaimStatus? status, int page, int pageSize, CancellationToken ct = default)
        {
            var query = db.ExpenseClaims.AsNoTracking().Where(c => c.EmployeeId == employeeId);
            if (status.HasValue)
                query = query.Where(c => c.Status == status.Value);

            var total = await query.CountAsync(ct);
            var items = await query
                .Include(c => c.Items)
                .Include(c => c.TravelRequest)
                .Include(c => c.ApprovalSteps).ThenInclude(a => a.Approver)
                .AsSplitQuery()
                .OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .ToListAsync(ct);

            return (items, total);
        }

        public async Task<(List<ExpenseClaim> Items, int TotalCount)> GetByStatusAsync(
            ClaimStatus status, int page, int pageSize, CancellationToken ct = default)
        {
            var query = db.ExpenseClaims.AsNoTracking().Where(c => c.Status == status);

            var total = await query.CountAsync(ct);
            var items = await query
                .Include(c => c.Items)
                .Include(c => c.Employee)
                .Include(c => c.TravelRequest)
                .Include(c => c.ApprovalSteps).ThenInclude(a => a.Approver)
                .AsSplitQuery()
                .OrderBy(c => c.CreatedAt).ThenBy(c => c.Id)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .ToListAsync(ct);

            return (items, total);
        }

        public Task<bool> HasActiveClaimAsync(int travelRequestId, CancellationToken ct = default) =>
            db.ExpenseClaims.AnyAsync(c => c.TravelRequestId == travelRequestId && c.Status != ClaimStatus.Rejected, ct);

        public Task<ApprovalStep?> GetStepForDecisionAsync(int stepId, CancellationToken ct = default) =>
            db.ApprovalSteps
                .Include(s => s.ExpenseClaim!).ThenInclude(c => c.ApprovalSteps)
                .FirstOrDefaultAsync(s => s.Id == stepId && s.ExpenseClaimId != null, ct);

        public Task<List<ApprovalStep>> GetPendingStepsForAsync(int employeeId, CancellationToken ct = default) =>
            db.ApprovalSteps.AsNoTrackingWithIdentityResolution()
                .Where(s => s.ExpenseClaimId != null
                            && s.Decision == ApprovalDecision.Pending
                            && (s.ApproverId == employeeId || s.DelegatedToId == employeeId)
                            && s.ExpenseClaim!.Status == ClaimStatus.InApproval
                            && !db.ApprovalSteps.Any(o => o.ExpenseClaimId == s.ExpenseClaimId
                                                          && o.Sequence < s.Sequence
                                                          && o.Decision != ApprovalDecision.Approved))
                .Include(s => s.ExpenseClaim!).ThenInclude(c => c.Items)
                .Include(s => s.ExpenseClaim!).ThenInclude(c => c.Employee)
                .Include(s => s.ExpenseClaim!).ThenInclude(c => c.TravelRequest)
                .Include(s => s.ExpenseClaim!).ThenInclude(c => c.ApprovalSteps).ThenInclude(a => a.Approver)
                .AsSplitQuery()
                .OrderBy(s => s.DueAt).ThenBy(s => s.Id)
                .ToListAsync(ct);

        public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);

    }
}
