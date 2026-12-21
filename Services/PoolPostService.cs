using Microsoft.EntityFrameworkCore;
using CRbooru.Data;
using CRbooru.Models;

namespace CRbooru.Services;

public class PoolPostService(CRbooruContext context)
{
    public async Task AddPoolPostAsync(int poolId, int postId)
    {
        context.PoolPosts.Add(new PoolPost{
            PoolId = poolId,
            PostId = postId
        });
        await context.SaveChangesAsync();
    }

    public async Task RemovePoolPostAsync(int poolId, int postId)
    {
        await context.PoolPosts
            .Where(p => p.PoolId == poolId && p.PostId == postId)
            .ExecuteDeleteAsync();
        await context.SaveChangesAsync();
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
