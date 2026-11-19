using game_vs_backend.Common.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace game_vs_backend.Data.Interceptors;

public class AuditSaveChangesInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        FillTimestamps(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        FillTimestamps(eventData.Context);
        return ValueTask.FromResult(result);
    }

    private static void FillTimestamps(DbContext? context)
    {
        if (context is null)
            return;

        // Entries 会检测普通属性的变化；先取快照，避免修改状态影响遍
        var entries = context.ChangeTracker.Entries().ToArray();
        var utcNow = DateTime.UtcNow;

        foreach (var entry in entries)
        {
            if (entry.State == EntityState.Added)
            {
                if (entry.Entity is ICreatedAt createdEntity)
                    createdEntity.CreatedAtUtc = utcNow;

                if (entry.Entity is IUpdatedAt updatedEntity)
                    updatedEntity.UpdatedAtUtc = utcNow;
            }
            else if (entry.State == EntityState.Modified)
            {
                // 创建时间只在新增时填写，更新时保留原值
                if (entry.Entity is ICreatedAt)
                {
                    var createdAt = entry.Property(nameof(ICreatedAt.CreatedAtUtc));
                    createdAt.CurrentValue = createdAt.OriginalValue;
                    createdAt.IsModified = false;
                }

                if (entry.State == EntityState.Modified && entry.Entity is IUpdatedAt updatedEntity)
                {
                    updatedEntity.UpdatedAtUtc = utcNow;
                    entry.Property(nameof(IUpdatedAt.UpdatedAtUtc)).IsModified = true;
                }
            }
        }
    }
}
