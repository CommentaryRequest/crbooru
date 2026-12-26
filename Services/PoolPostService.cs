using Microsoft.EntityFrameworkCore;
using CRbooru.Data;
using CRbooru.Models;

namespace CRbooru.Services;

public class PoolPostService(CRbooruContext context, ILogger<PoolPostService> logger)
{
    public async Task AddPoolPostAsync(int poolId, int postId)
    {
        context.PoolPosts.Add(new PoolPost{
            PoolId = poolId,
            PostId = postId
        });
        await context.SaveChangesAsync();
        
        logger.LogInformation("Added post #{PostId} to pool #{PoolId}", postId, poolId);
    }

    public async Task RemovePoolPostAsync(int poolId, int postId)
    {
        var deleted = await context.PoolPosts
            .Where(p => p.PoolId == poolId && p.PostId == postId)
            .ExecuteDeleteAsync();

        if (deleted > 0) {
            logger.LogInformation("Removed post #{PostId} from pool #{PoolId}", postId, poolId);
        }
    }

    public async Task<List<Pool>> GetPostPools(int postId)
    {
        return await context.PoolPosts
            .Where(p => p.PostId == postId)
            .Join(
                context.Pools,
                pp => pp.PoolId,
                p => p.Id,
                (pp, p) => p
            )
            .Where(p => !p.IsDeleted)
            .ToListAsync();
    }
}
