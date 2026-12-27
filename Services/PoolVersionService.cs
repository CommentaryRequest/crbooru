using Microsoft.EntityFrameworkCore;
using CRbooru.Data;
using CRbooru.Models;
using CRbooru.Logical;

namespace CRbooru.Services;

public class PoolVersionService(CRbooruContext context, ILogger<PoolVersionService> logger)
{
    private IQueryable<PoolVersion> getPoolVersions()
    {
        return context.PoolVersions
.Include(v => v.Updater)
            .Include(v => v.Pool);
    }

    public IQueryable<PoolVersion> Query(int? poolId, int? updaterId)
    {
        IQueryable<PoolVersion> query = getPoolVersions();

        if (poolId != null) {
            query = query.Where(v => v.PoolId == poolId);
        }
        if (updaterId != null) {
            query = query.Where(v => v.UpdaterId == updaterId);
        }

        return query;
    }

    public List<PoolVersion> List(int? poolId, int? updaterId, bool orderAscending = false)
    {
        IQueryable<PoolVersion> query = Query(poolId, updaterId);
        query = orderAscending
            ? query.OrderBy(v => v.Id)
            : query.OrderByDescending(v => v.Id);
        return query.ToList();
    }

    public async Task AddAsync(PoolVersion version, bool bypassValidation = false)
    {
        var pool = version.Pool;
        if (!bypassValidation &&
            version.NewName == null &&
            !version.DescriptionChanged &&
            version.NewState == pool.PostIds) {
            logger.LogDebug("Attempted to add empty or unchanged pool version to {Pool}", pool);
            return;
        }

        var versions = List(pool.Id, null, true);
        if (versions.Any()) {
            var lastVersion = versions[^1];
            if (lastVersion.UpdaterId == version.UpdaterId &&
                DateTime.UtcNow - lastVersion.CreatedAt < TimeSpan.FromHours(1)) {
                PoolVersion mergedVersion = PoolVersionMerger.Merge(lastVersion, version, versions);
                lastVersion.NewState = mergedVersion.NewState;
                lastVersion.NewName = mergedVersion.NewName;
                lastVersion.NewDescription = mergedVersion.NewDescription;
                lastVersion.DescriptionChanged = mergedVersion.DescriptionChanged;
                await context.SaveChangesAsync();
                logger.LogInformation("Merged last pool version for {Pool}: {LastVersion}", pool, lastVersion);
                return;
            }
        }

        context.PoolVersions.Add(version);
        logger.LogInformation("Added pool version for {Pool}: {Version}", pool, version);        

        await context.SaveChangesAsync();
    }
}
