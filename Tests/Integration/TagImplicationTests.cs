using CRbooru.Models;
using CRbooru.Services;
using CRbooru.Data;
using Microsoft.AspNetCore.Authorization.Infrastructure;

namespace CRbooru.Tests.Integration;

public class TagImplicationTests(CustomWebApplicationFactory<Program> factory) : DatabaseLifetime(factory),
    IClassFixture<CustomWebApplicationFactory<Program>>
{
    [Fact]
    public async Task AddTags_WithImplications_AddsImpliedTags()
    {
        using var scope = CreateScope();
        var tagService = GetService<TagService>(scope);
        var postUpdate = GetService<PostUpdateService>(scope);
        var tagImplications = GetService<TagImplicationService>(scope);

        var user = ModelCreator.CreateUser("test", UserRole.Member);
        var tags = await tagService.ResolveTags(["1girl", "solo"]);
        await tagImplications.AddAsync(tags.ElementAt(1), tags.ElementAt(0)); // imply solo -> 1girl
        var post = ModelCreator.CreatePost(user, PostRating.General, null, null);

        await postUpdate.UpdateTags(post, ["solo"], []);
        Assert.Contains(tags.ElementAt(0), post.Tags);
        Assert.Contains(tags.ElementAt(1), post.Tags);
    }

    [Fact]
    public async Task RemoveTags_ImpliedTags_PreventRemoval()
    {
        using var scope = CreateScope();
        var tagService = GetService<TagService>(scope);
        var postUpdate = GetService<PostUpdateService>(scope);
        var tagImplications = GetService<TagImplicationService>(scope);

        var user = ModelCreator.CreateUser("test", UserRole.Member);
        var tags = await tagService.ResolveTags(["1girl", "solo", "blonde_hair"]);
        await tagImplications.AddAsync(tags.ElementAt(1), tags.ElementAt(0)); // imply solo -> 1girl
        await tagImplications.AddAsync(tags.ElementAt(2), tags.ElementAt(1)); // imply blonde_hair -> solo
        var post = ModelCreator.CreatePost(user, PostRating.General, null, null);

        await postUpdate.UpdateTags(post, ["blonde_hair"], []);
        await postUpdate.UpdateTags(post, [], ["1girl"]);
        await postUpdate.UpdateTags(post, [], ["solo"]);

        Assert.Contains(tags.ElementAt(0), post.Tags);
        Assert.Contains(tags.ElementAt(1), post.Tags);
        Assert.Contains(tags.ElementAt(2), post.Tags);

        await postUpdate.UpdateTags(post, [], ["blonde_hair", "solo"]);

        Assert.Contains(tags.ElementAt(0), post.Tags);
        Assert.DoesNotContain(tags.ElementAt(1), post.Tags);
        Assert.DoesNotContain(tags.ElementAt(2), post.Tags);
    }

    [Fact]
    public async Task AddTags_ImplyAfterCreatePost_AddImpliedTags()
    {
        using var scope = CreateScope();
        var db = GetService<CRbooruContext>(scope);
        var tagService = GetService<TagService>(scope);
        var postUpdate = GetService<PostUpdateService>(scope);
        var tagImplications = GetService<TagImplicationService>(scope);
        var posts = GetService<PostService>(scope);

        await CreateSystemUser(scope);
        var user = ModelCreator.CreateUser("test", UserRole.Member);
        var tags = await tagService.ResolveTags(["1girl", "solo", "blonde_hair"]);
        var post = ModelCreator.CreatePost(user, PostRating.General, null, null);
        db.Posts.Add(post);
        await postUpdate.UpdateTags(post, ["solo"], []);

        var result1 = await tagImplications.AddAsync(tags.ElementAt(1), tags.ElementAt(0)); // imply solo -> 1girl
        var implication1 = result1.Value;
        
        var result2 = await tagImplications.AddAsync(tags.ElementAt(0), tags.ElementAt(2)); // imply 1girl -> blonde_hair
        var implication2 = result2.Value;
        
        Assert.True(result1.Success);
        Assert.True(result2.Success);
        Assert.NotNull(implication1);
        Assert.NotNull(implication2);
        
        await posts.UpdateImplicationsAsync(implication1);
        await posts.UpdateImplicationsAsync(implication2);

        Assert.Contains(tags.ElementAt(0), post.Tags);
        Assert.Contains(tags.ElementAt(2), post.Tags);
    }

    [Fact]
    public async Task AddTags_RemovedImplication_DoesNotAddImpliedTags()
    {
        using var scope = CreateScope();
        var db = GetService<CRbooruContext>(scope);
        var tagService = GetService<TagService>(scope);
        var postUpdate = GetService<PostUpdateService>(scope);
        var tagImplications = GetService<TagImplicationService>(scope);

        await CreateSystemUser(scope);
        var user = ModelCreator.CreateUser("test", UserRole.Member);
        var tags = await tagService.ResolveTags(["1girl", "solo"]);
        var post = ModelCreator.CreatePost(user, PostRating.General, null, null);
        db.Posts.Add(post);

        var result = await tagImplications.AddAsync(tags.ElementAt(0), tags.ElementAt(1)); // imply 1girl -> solo
        var implication = result.Value;
        
        Assert.True(result.Success);
        Assert.NotNull(implication);

        await postUpdate.UpdateTags(post, ["1girl"], []);
        Assert.Contains(tags.ElementAt(0), post.Tags);
        Assert.Contains(tags.ElementAt(1), post.Tags);

        await tagImplications.RemoveAsync(implication); // unimply 1girl -> solo

        await postUpdate.UpdateTags(post, [], ["1girl", "solo"]);
        await postUpdate.UpdateTags(post, ["1girl"], []);
        Assert.Contains(tags.ElementAt(0), post.Tags);
        Assert.DoesNotContain(tags.ElementAt(1), post.Tags);
    }
}
