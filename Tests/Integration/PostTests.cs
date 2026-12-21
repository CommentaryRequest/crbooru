using CRbooru.Data;
using CRbooru.Logical;
using CRbooru.Models;
using CRbooru.Models.FormModels;
using CRbooru.Services;
using Xunit.Abstractions;

namespace CRbooru.Tests.Integration;

public class PostTests
    : DatabaseLifetime,
      IClassFixture<CustomWebApplicationFactory<Program>>
{
    public PostTests(CustomWebApplicationFactory<Program> factory) : base(factory)
    {
    }

    [Fact]
    public async Task CreateAsync_ValidData_CreatesCorrectPost()
    {
        using var scope = CreateScope();
        var mediaAssets = GetService<MediaAssetService>(scope);
        var postCreate = GetService<PostCreateService>(scope);
        var users = GetService<UserService>(scope);

        var user = ModelCreator.CreateUser("NewUser", UserRole.Member);
        await users.Add(user);
        
        var upload = await ModelCreator.CreateUpload(scope, user, ModelCreator.CreateDummyMediaAsset());

        var formModel = new NewPostFormModel {
            UploadId = upload.Id,
            UploadMediaAssetId = upload.UploadMediaAssets[0].Id,
            Source = "https://example.com",
            Rating = PostRating.General,
            TagString = "art:bkub copy:touhou char:cirno 1girl solo meta:highres"
        };

        var result = await postCreate.CreateAsync(user, formModel);
        var post = result.Value;

        Assert.True(result.Success);
        Assert.NotNull(post);
        Assert.Equal(user.Id, post.Uploader.Id);
        Assert.Equal(upload.UploadMediaAssets[0].MediaAssetId, post.MediaAsset.Id);
        Assert.Equal(PostRating.General, post.Rating);
        Assert.Equal("https://example.com", post.Source);
        Assert.Null(post.ParentId);
    }

    [Fact]
    public async Task CreateAsync_MissingUploadMediaAsset_Fails()
    {
        using var scope = CreateScope();
        var postCreate = GetService<PostCreateService>(scope);
        var users = GetService<UserService>(scope);

        var user = ModelCreator.CreateUser("NewUser", UserRole.Member);
        await users.Add(user);

        var upload = await ModelCreator.CreateUpload(scope, user, ModelCreator.CreateDummyMediaAsset());

        var formModel = new NewPostFormModel {
            UploadId = upload.Id,
            UploadMediaAssetId = 2,
            Rating = PostRating.General,
            TagString = "1girl"
        };

        var result = await postCreate.CreateAsync(user, formModel);
        Assert.False(result.Success);
    }

    [Fact]
    public async Task CreateAsync_InvalidParent_Fails()
    {
        using var scope = CreateScope();
        var postCreate = GetService<PostCreateService>(scope);
        var users = GetService<UserService>(scope);

        var user = ModelCreator.CreateUser("NewUser", UserRole.Member);
        await users.Add(user);
        
        var upload = await ModelCreator.CreateUpload(scope, user, ModelCreator.CreateDummyMediaAsset());

        var formModel = new NewPostFormModel {
            UploadMediaAssetId = upload.UploadMediaAssets[0].Id,
            Rating = PostRating.General,
            TagString = "1girl",
            Parent = 20
        };

        var result = await postCreate.CreateAsync(user, formModel);
        Assert.False(result.Success);
    }

    [Fact]
    public async Task EditAsync_UpdateTagsParentAndSource_UpdatePostAndCreatesVersion()
    {
        using var scope = CreateScope();
        var db = GetService<CRbooruContext>(scope);
        var postCreate = GetService<PostCreateService>(scope);
        var posts = GetService<PostService>(scope);
        var users = GetService<UserService>(scope);
        var postVersions = GetService<PostVersionService>(scope);

        var user = ModelCreator.CreateUser("NewUser", UserRole.Member);
        await users.Add(user);

        var upload1 = await ModelCreator.CreateUpload(scope, user, ModelCreator.CreateDummyMediaAsset());
        var upload2 = await ModelCreator.CreateUpload(scope, user, ModelCreator.CreateDummyMediaAsset());

        var createForm = new NewPostFormModel {
            UploadId = upload1.Id,
            UploadMediaAssetId = upload1.UploadMediaAssets[0].Id,
            Rating = PostRating.General,
            TagString = "copy:touhou"
        };
        var result1 = await postCreate.CreateAsync(user, createForm);
        var post1 = result1.Value;
        Assert.True(result1.Success);
        Assert.NotNull(post1);

        createForm = new NewPostFormModel {
            UploadId = upload2.Id,
            UploadMediaAssetId = upload2.UploadMediaAssets[0].Id,
            Rating = PostRating.Sensitive,
            TagString = "copy:original",
            Parent = post1.Id
        };
        var result2 = await postCreate.CreateAsync(user, createForm);
        var post2 = result2.Value;
        Assert.True(result2.Success);
        Assert.NotNull(post2);

        // Offset the 2nd post's initial version back by like a year
        // so that it definitely doesn't merge
        var postVersion = postVersions.List(post2.Id, null);
        postVersion[0].CreatedAt = new DateTime(2025, 10, 26, 12, 0, 0);
        await db.SaveChangesAsync();

        var editForm = new PostFormModel {
            Rating = PostRating.Questionable,
            TagString = "touhou 1girl solo",
            Parent = null,
            Source = "https://example.com"
        };
        await posts.EditAsync(user, post2, editForm);

        // check for post's new state
        Assert.Equal(PostRating.Questionable, post2.Rating);
        Assert.Equal("touhou \n1girl solo \n", TagParser.BuildTagString(post2.Tags));
        Assert.Null(post2.ParentId);
        Assert.Equal("https://example.com", post2.Source);

        // check new post version
        var newVersion = postVersions.List(post2.Id, null, true)[1];
        Assert.NotNull(newVersion.AddedTags);
        Assert.Equal(["touhou", "1girl", "solo"], newVersion.AddedTags);
        Assert.NotNull(newVersion.RemovedTags);
        Assert.Equal(["original"], newVersion.RemovedTags);
        Assert.NotNull(newVersion.NewRating);
        Assert.Equal(PostRating.Questionable, newVersion.NewRating);
        Assert.True(newVersion.SourceChanged);
        Assert.NotNull(newVersion.NewSource);
        Assert.Equal("https://example.com", newVersion.NewSource);
        Assert.True(newVersion.ParentChanged);
        Assert.Null(newVersion.NewParent);
    }

    [Fact]
    public async Task EditAsync_AddMetaTags_Works()
    {
        using var scope = CreateScope();
        var postCreate = GetService<PostCreateService>(scope);
        var posts = GetService<PostService>(scope);
        var users = GetService<UserService>(scope);
        var pools = GetService<PoolService>(scope);
        var poolPosts = GetService<PoolPostService>(scope);

        var user = ModelCreator.CreateUser("NewUser", UserRole.Member);
        await users.Add(user);
        
        var poolFormModel = new PoolFormModel {
            Name = "a",
            Description = "",
            PostIds = ""
        };
        var pool = await pools.CreateAsync(user, poolFormModel);

        var upload1 = await ModelCreator.CreateUpload(scope, user, ModelCreator.CreateDummyMediaAsset());
        var upload2 = await ModelCreator.CreateUpload(scope, user, ModelCreator.CreateDummyMediaAsset());

        var createForm = new NewPostFormModel {
            UploadId = upload1.Id,
            UploadMediaAssetId = upload1.UploadMediaAssets[0].Id,
            Rating = PostRating.General,
            TagString = "copy:touhou"
        };
        var result1 = await postCreate.CreateAsync(user, createForm);
        var post1 = result1.Value;
        Assert.True(result1.Success);
        Assert.NotNull(post1);

        createForm = new NewPostFormModel {
            UploadId = upload2.Id,
            UploadMediaAssetId = upload2.UploadMediaAssets[0].Id,
            Rating = PostRating.General,
            TagString = "copy:original",
            Parent = post1.Id
        };
        var result2 = await postCreate.CreateAsync(user, createForm);
        var post2 = result2.Value;
        Assert.True(result2.Success);
        Assert.NotNull(post2);

        var editForm = new PostFormModel {
            Rating = PostRating.General,
            TagString = "parent:none rating:e source:source123 pool:1"
        };
        await posts.EditAsync(user, post2, editForm);

        var postPools = await poolPosts.GetPostPools(post2.Id);

        Assert.Null(post2.ParentId);
        Assert.Equal(PostRating.Explicit, post2.Rating);
        Assert.Equal("source123", post2.Source);
        Assert.Equal(pool, postPools[0]);
    }

    [Fact]
    public async Task EditAsync_ChangeTagCategoryByDuplicatingWithCategoryPrefix_Works()
    {
        using var scope = CreateScope();
        var users = GetService<UserService>(scope);
        var postCreate = GetService<PostCreateService>(scope);
        var posts = GetService<PostService>(scope);
        var tags = GetService<TagService>(scope);

        var user = ModelCreator.CreateUser("NewUser", UserRole.Member);
        await users.Add(user);

        var upload = await ModelCreator.CreateUpload(scope, user, ModelCreator.CreateDummyMediaAsset());

        var createForm = new NewPostFormModel {
            UploadId = upload.Id,
            UploadMediaAssetId = upload.UploadMediaAssets[0].Id,
            Rating = PostRating.General,
            TagString = "1girl"
        };

        var result = await postCreate.CreateAsync(user, createForm);
        var post = result.Value;
        Assert.True(result.Success);
        Assert.NotNull(post);

        var editForm = new PostFormModel {
            Rating = PostRating.General,
            TagString = "1girl char:1girl"
        };
        
        await posts.EditAsync(user, post, editForm);

        var tag = await tags.ByName("1girl");
        Assert.NotNull(tag);
        Assert.Equal(1, tag.PostCount);
        Assert.Equal(TagCategory.Character, tag.Category);
        Assert.Equal(tag, post.Tags.ElementAt(0));
    }
    
    [Fact]
    public async Task EditAsync_ChangeTagCategoryByPrefixingExistingTag_Works()
    {
        using var scope = CreateScope();
        var users = GetService<UserService>(scope);
        var postCreate = GetService<PostCreateService>(scope);
        var posts = GetService<PostService>(scope);
        var tags = GetService<TagService>(scope);

        var user = ModelCreator.CreateUser("NewUser", UserRole.Member);
        await users.Add(user);

        var upload = await ModelCreator.CreateUpload(scope, user, ModelCreator.CreateDummyMediaAsset());

        var createForm = new NewPostFormModel {
            UploadId = upload.Id,
            UploadMediaAssetId = upload.UploadMediaAssets[0].Id,
            Rating = PostRating.General,
            TagString = "1girl"
        };
        
        var result = await postCreate.CreateAsync(user, createForm);
        var post = result.Value;
        Assert.True(result.Success);
        Assert.NotNull(post);

        var editForm = new PostFormModel {
            Rating = PostRating.General,
            TagString = "char:1girl"
        };
        
        await posts.EditAsync(user, post, editForm);

        var tag = await tags.ByName("1girl");
        Assert.NotNull(tag);
        Assert.Equal(1, tag.PostCount);
        Assert.Equal(TagCategory.Character, tag.Category);
        Assert.Equal(tag, post.Tags.ElementAt(0));
    }
}
