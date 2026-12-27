using CRbooru.Data;
using CRbooru.Extensions;
using CRbooru.Logical;
using CRbooru.Models;
using CRbooru.Models.FormModels;

namespace CRbooru.Services;

public class PostCreateService(
    CRbooruContext context,
    PostService posts,
    ArtistCommentaryService commentaries,
    UploadMediaAssetService uploadMediaAssets,
    PostUpdateService postUpdate,
    PostVersionService versions,
    PoolUpdateService poolUpdate,
    UploadService uploads,
    ILogger<PostCreateService> logger)
{
    public async Task<ServiceResult<Post>> CreateAsync(User uploader, NewPostFormModel form)
    {
        // Check if the upload exists and the user can access it
        var upload = await uploads.Get(form.UploadId);
        if (upload == null) {
            var result = ServiceResult<Post>.Fail(ServiceStatus.NotFound, $"Upload #{form.UploadId} not found");
            logger.LogServiceResult(result, "Create post");
            return result;
        }
        if (!uploader.IsAdmin() && upload.Uploader.Id != uploader.Id) {
            logger.LogDebug("{User} does not have access to {Upload}", uploader, upload);
            return ServiceResult<Post>.Fail(ServiceStatus.Forbid);
        }
        
        // Check upload media asset existence
        var uma = await uploadMediaAssets.Get(form.UploadMediaAssetId);
        if (uma == null) {
            var result = ServiceResult<Post>.Fail(ServiceStatus.NotFound, $"Upload media asset #{form.UploadMediaAssetId} not found");
            logger.LogServiceResult(result, "Create post");
            return result;
        }

        var mediaAsset = uma.MediaAsset;

        // Check if the post is a duplicate of an existing post
        var existingPost = await posts.ByMediaAsset(mediaAsset.Id);
        if (existingPost != null) {
            logger.LogDebug("Duplicate of {ExistingPost}", existingPost);
            return ServiceResult<Post>.Fail(ServiceStatus.Duplicate, $"Duplicate of post #{existingPost.Id}", existingPost);
        }
        
        if (form.Parent != null) {
            var parentPost = await posts.Get((int)form.Parent);
            if (parentPost == null) {
                var result = ServiceResult<Post>.Fail(ServiceStatus.Invalid, $"Parent post #{form.Parent} not found");
                logger.LogServiceResult(result, "Create post");
                return result;
            }
        }

        var tags = TagParser.SplitTags(form.TagString);

        var post = new Post(uploader, mediaAsset, form.Rating, form.Source, form.Parent);
        PostUpdateResult updateResult;
        
        // Apply tags to the post
        try {
            updateResult = await postUpdate.UpdateTags(post, tags); // TODO convert this garbage to use a serviceresult like a real service
        } catch (TagValidationException exc) {
            var result = ServiceResult<Post>.Fail(ServiceStatus.Invalid, $"Tag validation failed: {exc.Message}");
            logger.LogServiceResult(result, "Create post");
            return result;
        }
        
        context.Posts.Add(post);
        await context.SaveChangesAsync();

        // Apply pools from the tag box
        await poolUpdate.UpdatePostPoolsAsync(uploader, post.Id, updateResult.PoolUpdate);

        // Create the initial post version
        await versions.Add(new PostVersion(post.Id, uploader.Id, updateResult.TagDiff.Added, null, post.Rating, post.Source, true, post.ParentId, true));
        
        // Add commentary if present
        if (form.HasCommentary()) {
            logger.LogDebug("Commentary present in form, adding to post");
            await commentaries.CreateOrUpdateAsync(uploader, post.Id, form.OriginalTitle, form.OriginalDescription, form.TranslatedTitle, form.TranslatedDescription);
        }
        
        logger.LogInformation("Created new {Post}", post);

        return ServiceResult<Post>.Ok(post, PostNoticeBuilder.BuildPostNotice(updateResult.TagDiff.NewTags));
    }
}