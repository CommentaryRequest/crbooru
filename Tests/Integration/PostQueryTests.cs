using CRbooru.Models;
using CRbooru.Services;
using CRbooru.Logical;
using CRbooru.Models.FormModels;
using Microsoft.EntityFrameworkCore;

namespace CRbooru.Tests.Integration;

public class PostQueryTests
    : DatabaseLifetime,
      IClassFixture<CustomWebApplicationFactory<Program>>
{
    public PostQueryTests(CustomWebApplicationFactory<Program> factory) : base(factory)
    {
    }

    private async Task<User> createUserAsync(UserService users, string name)
    {
        var user = ModelCreator.CreateUser(name, UserRole.Member);
        await users.Add(user);
        return user;
    }

    private async Task<Post> createPostAsync(IServiceScope scope,
        User uploader,
        string tags = "1girl",
        PostRating rating = PostRating.General,
        string? source = null,
        int? parent = null)
    {
        var postCreate = GetService<PostCreateService>(scope);
        
        var asset = ModelCreator.CreateDummyMediaAsset();
        var upload = await ModelCreator.CreateUpload(scope, uploader, asset);

        return (await postCreate.CreateAsync(uploader, new NewPostFormModel {
            UploadId = upload.Id,
            UploadMediaAssetId = upload.UploadMediaAssets[0].Id,
            Rating = rating,
            Source = source,
            TagString = tags,
            Parent = parent
        })).Value!;
    }

    private static async Task<(List<int> Ids, int Limit)> searchAsync(
        PostService posts,
        params SearchTerm[] terms)
    {
        var (query, limit) = posts.QuerySearch(terms.ToList());
        var ids = await query.Select(p => p.Id).ToListAsync();

        return (ids, limit);
    }

    [Fact]
    public async Task QuerySearchAsync_NoTerms_ReturnsAllPostsInDescendingIdOrder()
    {
        using var scope = CreateScope();
        var postCreate = GetService<PostCreateService>(scope);
        var posts = GetService<PostService>(scope);
        var users = GetService<UserService>(scope);
        var mediaAssets = GetService<MediaAssetService>(scope);

        var user = await createUserAsync(users, "SearchUser");

        var post1 = await createPostAsync(scope, user);
        var post2 = await createPostAsync(scope, user);
        var post3 = await createPostAsync(scope, user);

        var (ids, limit) = await searchAsync(posts);

        Assert.Equal([post3.Id, post2.Id, post1.Id], ids);
        Assert.True(limit > 0);
    }

    [Fact]
    public async Task QuerySearchAsync_TagFilters_MatchesAndNegatesTags()
    {
        using var scope = CreateScope();
        var posts = GetService<PostService>(scope);
        var users = GetService<UserService>(scope);

        var user = await createUserAsync(users, "SearchUser");

        var matching = await createPostAsync(scope, user, tags: "touhou cirno 1girl");
        await createPostAsync(scope, user, tags: "touhou reimu 1girl");
        var excluded = await createPostAsync(scope, user, tags: "vocaloid miku 1girl");

        var (ids, _) = await searchAsync(
            posts,
            new SearchTerm(SearchTermType.Tag, "touhou", false),
            new SearchTerm(SearchTermType.Tag, "cirno", false));

        Assert.Equal([matching.Id], ids);

        (ids, _) = await searchAsync(
            posts,
            new SearchTerm(SearchTermType.Tag, "touhou", true),
            new SearchTerm(SearchTermType.Tag, "cirno", false));

        Assert.Empty(ids);

        (ids, _) = await searchAsync(
            posts,
            new SearchTerm(SearchTermType.Tag, "touhou", true));

        Assert.Contains(excluded.Id, ids);
        Assert.DoesNotContain(matching.Id, ids);
    }

    [Fact]
    public async Task QuerySearchAsync_RatingFilters_MatchesAndNegatesRating()
    {
        using var scope = CreateScope();
        var posts = GetService<PostService>(scope);
        var users = GetService<UserService>(scope);

        var user = await createUserAsync(users, "SearchUser");

        var general = await createPostAsync(scope, user, rating: PostRating.General);
        var explicitPost = await createPostAsync(scope, user, rating: PostRating.Explicit);

        var (ids, _) = await searchAsync(
            posts,
            new SearchTerm(SearchTermType.Rating, "g", false));

        Assert.Equal([general.Id], ids);

        (ids, _) = await searchAsync(
            posts,
            new SearchTerm(SearchTermType.Rating, "g", true));

        Assert.Contains(explicitPost.Id, ids);
        Assert.DoesNotContain(general.Id, ids);
    }

    [Fact]
    public async Task QuerySearchAsync_IdFilters_MatchesExactIdAndNegatesIt()
    {
        using var scope = CreateScope();
        var posts = GetService<PostService>(scope);
        var users = GetService<UserService>(scope);

        var user = await createUserAsync(users, "SearchUser");

        var post1 = await createPostAsync(scope, user);
        var post2 = await createPostAsync(scope, user);
        var post3 = await createPostAsync(scope, user);

        var (ids, _) = await searchAsync(
            posts,
            new SearchTerm(SearchTermType.Id, post2.Id.ToString(), false));

        Assert.Equal([post2.Id], ids);

        (ids, _) = await searchAsync(
            posts,
            new SearchTerm(SearchTermType.Id, post2.Id.ToString(), true));

        Assert.DoesNotContain(post2.Id, ids);
        Assert.Contains(post1.Id, ids);
        Assert.Contains(post3.Id, ids);
    }

    [Fact]
    public async Task QuerySearchAsync_IdRange_MatchesInclusiveBounds()
    {
        using var scope = CreateScope();
        var posts = GetService<PostService>(scope);
        var users = GetService<UserService>(scope);

        var user = await createUserAsync(users, "SearchUser");

        var post1 = await createPostAsync(scope, user);
        var post2 = await createPostAsync(scope, user);
        var post3 = await createPostAsync(scope, user);
        var post4 = await createPostAsync(scope, user);

        var range = $"{post2.Id}..{post3.Id}";

        var (ids, _) = await searchAsync(
            posts,
            new SearchTerm(SearchTermType.Id, range, false));

        Assert.Equal([post3.Id, post2.Id], ids);

        (ids, _) = await searchAsync(
            posts,
            new SearchTerm(SearchTermType.Id, range, true));

        Assert.DoesNotContain(post2.Id, ids);
        Assert.DoesNotContain(post3.Id, ids);
        Assert.Contains(post1.Id, ids);
        Assert.Contains(post4.Id, ids);
    }

    [Fact]
    public async Task QuerySearchAsync_UserFiltersByUploaderName()
    {
        using var scope = CreateScope();
        var posts = GetService<PostService>(scope);
        var users = GetService<UserService>(scope);

        var user1 = await createUserAsync(users, "SearchUser1");
        var user2 = await createUserAsync(users, "SearchUser2");

        var post1 = await createPostAsync(scope, user1);
        await createPostAsync(scope, user2);

        var (ids, _) = await searchAsync(
            posts,
            new SearchTerm(SearchTermType.User, user1.Name, false));

        Assert.Equal([post1.Id], ids);

        (ids, _) = await searchAsync(
            posts,
            new SearchTerm(SearchTermType.User, user1.Name, true));

        Assert.DoesNotContain(post1.Id, ids);
    }

    [Fact]
    public async Task QuerySearchAsync_LimitChangesReturnedLimitWithoutFilteringPosts()
    {
        using var scope = CreateScope();
        var posts = GetService<PostService>(scope);
        var users = GetService<UserService>(scope);

        var user = await createUserAsync(users, "SearchUser");

        var post1 = await createPostAsync(scope, user);
        var post2 = await createPostAsync(scope, user);

        var (ids, limit) = await searchAsync(
            posts,
            new SearchTerm(SearchTermType.Limit, "1", false));

        Assert.Equal(1, limit);
        Assert.Equal([post2.Id, post1.Id], ids);
    }

    [Fact]
    public async Task QuerySearchAsync_ParentFilters_MatchesParentAndChildren()
    {
        using var scope = CreateScope();
        var posts = GetService<PostService>(scope);
        var users = GetService<UserService>(scope);

        var user = await createUserAsync(users, "SearchUser");

        var parent = await createPostAsync(scope, user);
        var child = await createPostAsync(scope, user, parent: parent.Id);
        var unrelated = await createPostAsync(scope, user);

        var (ids, _) = await searchAsync(
            posts,
            new SearchTerm(SearchTermType.Parent, parent.Id.ToString(), false));

        Assert.Contains(parent.Id, ids);
        Assert.Contains(child.Id, ids);
        Assert.DoesNotContain(unrelated.Id, ids);

        (ids, _) = await searchAsync(
            posts,
            new SearchTerm(SearchTermType.Parent, parent.Id.ToString(), true));

        Assert.DoesNotContain(parent.Id, ids);
        Assert.DoesNotContain(child.Id, ids);
        Assert.Contains(unrelated.Id, ids);
    }

    [Fact]
    public async Task QuerySearchAsync_ParentNoneAndAny_FilterCorrectly()
    {
        using var scope = CreateScope();
        var posts = GetService<PostService>(scope);
        var users = GetService<UserService>(scope);

        var user = await createUserAsync(users, "SearchUser");

        var parent = await createPostAsync(scope, user);
        var child = await createPostAsync(scope, user, parent: parent.Id);

        var (ids, _) = await searchAsync(
            posts,
            new SearchTerm(SearchTermType.Parent, "none", false));

        Assert.Contains(parent.Id, ids);
        Assert.DoesNotContain(child.Id, ids);

        (ids, _) = await searchAsync(
            posts,
            new SearchTerm(SearchTermType.Parent, "any", false));

        Assert.Equal([child.Id], ids);
    }

    [Fact]
    public async Task QuerySearchAsync_ChildNoneAndAny_FilterCorrectly()
    {
        using var scope = CreateScope();
        var posts = GetService<PostService>(scope);
        var users = GetService<UserService>(scope);

        var user = await createUserAsync(users, "SearchUser");

        var parent = await createPostAsync(scope, user);
        var child = await createPostAsync(scope, user, parent: parent.Id);

        var (ids, _) = await searchAsync(
            posts,
            new SearchTerm(SearchTermType.Child, "any", false));

        Assert.Equal([parent.Id], ids);

        (ids, _) = await searchAsync(
            posts,
            new SearchTerm(SearchTermType.Child, "none", false));

        Assert.Equal([child.Id], ids);
    }

    [Fact]
    public async Task QuerySearchAsync_InvalidRatingAndId_AreIgnored()
    {
        using var scope = CreateScope();
        var posts = GetService<PostService>(scope);
        var users = GetService<UserService>(scope);

        var user = await createUserAsync(users, "SearchUser");

        var post1 = await createPostAsync(scope, user);
        var post2 = await createPostAsync(scope, user);

        var (ids, _) = await searchAsync(
            posts,
            new SearchTerm(SearchTermType.Rating, "not-a-rating", false),
            new SearchTerm(SearchTermType.Id, "not-an-id", false));

        Assert.Equal([post2.Id, post1.Id], ids);
    }
}
