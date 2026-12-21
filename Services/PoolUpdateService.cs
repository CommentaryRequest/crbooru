using Microsoft.EntityFrameworkCore;
using CRbooru.Data;
using CRbooru.Models;

namespace CRbooru.Services;

public class PoolUpdateService(CRbooruContext context, PoolPostService poolPosts, PoolVersionService poolVersions)
{
    private async Task createPoolVersion(User updater, Pool pool)
    {
        var version = new PoolVersion {
            UpdaterId = updater.Id,
            Updater = updater,
            PoolId = pool.Id,
            Pool = pool,
            NewState = pool.PostIds,
            NewName = null,
            NewDescription = null,
            DescriptionChanged = false
        };
        await poolVersions.AddAsync(version, true);
    }

    public async Task AppendAsync(Pool pool, int postId)
    {
        await poolPosts.AddPoolPostAsync(pool.Id, postId);
        pool.PostIds.Add(postId);
        await context.SaveChangesAsync();
    }

    public async Task RemoveAsync(Pool pool, int postId)
    {
        await poolPosts.RemovePoolPostAsync(pool.Id, postId);
        pool.PostIds.Remove(postId);
        await context.SaveChangesAsync();
    }

    public async Task UpdatePostPoolsAsync(User updater, int postId, PoolUpdate update)
    {
        if (update.ClearPools) {
            var pools = await poolPosts.GetPostPools(postId);
            foreach (var pool in pools) {
                await RemoveAsync(pool, postId);
                await createPoolVersion(updater, pool);
            }
            return;
        }

        foreach (var poolId in update.PoolIds) {
            var pool = await context.Pools.FirstOrDefaultAsync(p => p.Id == poolId);
            if (pool == null) {
                continue;
            }
            await AppendAsync(pool, postId);
            await createPoolVersion(updater, pool);
        }
    }
}
