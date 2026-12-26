using Microsoft.EntityFrameworkCore;
using CRbooru.Data;
using CRbooru.Models;
using CRbooru.Logical;
using CRbooru.Models.FormModels;

namespace CRbooru.Services;

public class PoolService(
    CRbooruContext context,
    PostService posts,
    PoolPostService poolPosts,
    PoolVersionService poolVersions,
    ILogger<PoolService> logger)
{
    private static void validatePoolName(PoolFormModel form)
    {
        if (string.IsNullOrWhiteSpace(form.Name)) {
            throw new ArgumentException("Pool name cannot be empty");
        }
    }

    public IQueryable<Pool> Query()
    {
        return context.Pools
            .OrderByDescending(p => p.Id);
    }

    public async Task<Pool?> GetAsync(int id)
    {
        return await context.Pools.FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<List<int>> ValidatePostList(HashSet<int> postIds)
    {
        var existingIds = await posts.Query()
            .Where(p => postIds.Contains(p.Id))
            .Select(p => p.Id)
            .ToHashSetAsync();

        return postIds.Where(existingIds.Contains).Distinct().ToList();
    }

    public async Task<Pool> CreateAsync(User creator, PoolFormModel form)
    {
        validatePoolName(form);

        var pool = new Pool {
            Name = form.Name,
            Description = form.Description,
            PostIds = await ValidatePostList(PostListParser.ParsePostList(form.PostIds))
        };

        context.Pools.Add(pool);
        await context.SaveChangesAsync();
        foreach (var postId in pool.PostIds) {
            await poolPosts.AddPoolPostAsync(pool.Id, postId);
        }

        var version = new PoolVersion {
            UpdaterId = creator.Id,
            PoolId = pool.Id,
            Pool = pool,
            NewState = pool.PostIds,
            NewName = pool.Name,
            NewDescription = pool.Description,
            DescriptionChanged = true
        };
        await poolVersions.AddAsync(version);
        
        logger.LogInformation("Created pool {Pool} by {Creator}", pool, creator);
        
        return pool;
    }

    public async Task<List<Post>> GetPostsAsync(Pool pool)
    {
        var postsById = await posts.Query()
            .Where(p => pool.PostIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id);

        return pool.PostIds
            .Where(postsById.ContainsKey)
            .Select(id => postsById[id])
            .ToList();
    }

    public async Task UpdateAsync(User updater, Pool pool, PoolFormModel form)
    {
        validatePoolName(form);

        var postIds = await ValidatePostList(PostListParser.ParsePostList(form.PostIds));
        var removedPostIds = pool.PostIds.Except(postIds).ToList();
        var addedPostIds = postIds.Except(pool.PostIds).Except(removedPostIds).ToList();
        
        foreach (var postId in removedPostIds) {
            await poolPosts.RemovePoolPostAsync(pool.Id, postId);
        }

        foreach (var postId in addedPostIds) {
            await poolPosts.AddPoolPostAsync(pool.Id, postId);
        }

        var descriptionChanged = pool.Description != form.Description;
        var version = new PoolVersion {
            UpdaterId = updater.Id,
            PoolId = pool.Id,
            Pool = pool,
            NewState = pool.PostIds.SequenceEqual(postIds) ? null : postIds,
            NewName = form.Name != pool.Name ? form.Name : null,
            NewDescription = descriptionChanged ? form.Description : null,
            DescriptionChanged = descriptionChanged
        };
        await poolVersions.AddAsync(version);

        pool.Name = form.Name;
        pool.Description = form.Description;
        pool.PostIds = postIds;
        
        logger.LogInformation("Updated {Pool} by {Updater}", pool, updater);

        await context.SaveChangesAsync();
    }
}
