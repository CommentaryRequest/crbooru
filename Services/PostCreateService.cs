using CRbooru.Data;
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
    UploadService uploads)
{
    public async Task<ServiceResult<Post>> CreateAsync(User uploader, NewPostFormModel form)
    {
        // Check if the upload exists and the user can access it
        var upload = await uploads.Get(form.UploadId);
        if (upload == null) {
            return ServiceResult<Post>.Fail(ServiceStatus.NotFound, $"Upload #{form.UploadId} not found");
        }
        if (!uploader.IsAdmin() && upload.Uploader.Id != uploader.Id) {
            return ServiceResult<Post>.Fail(ServiceStatus.Forbid);
        }
        
        // Check upload media asset existence
        var uma = await uploadMediaAssets.Get(form.UploadMediaAssetId);
        if (uma == null) {
            return ServiceResult<Post>.Fail(ServiceStatus.NotFound, $"Upload media asset #{form.UploadMediaAssetId} not found");
        }

        var mediaAsset = uma.MediaAsset;

        // Check if the post is a duplicate of an existing post
        var existingPost = await posts.ByMediaAsset(mediaAsset.Id);
        if (existingPost != null) {
            return ServiceResult<Post>.Fail(ServiceStatus.Duplicate, $"Duplicate of post #{existingPost.Id}", existingPost);
        }
        
        if (form.Parent != null) {
            var parentPost = await posts.Get((int)form.Parent);
            if (parentPost == null) {
                return ServiceResult<Post>.Fail(ServiceStatus.Invalid, $"Parent post #{form.Parent} not found");
            }
        }

        var tags = TagParser.SplitTags(form.TagString);

        var post = new Post(uploader, mediaAsset, form.Rating, form.Source, form.Parent);
        PostUpdateResult updateResult;
        
        // Apply tags to the post
        try {
            updateResult = await postUpdate.UpdateTags(post, tags);
        } catch (TagValidationException exc) {
            return ServiceResult<Post>.Fail(ServiceStatus.Invalid, $"Tag validation failed: {exc.Message}");
        }
        
        context.Posts.Add(post);
        await context.SaveChangesAsync();

        // Apply pools from the tag box
        await poolUpdate.UpdatePostPoolsAsync(uploader, post.Id, updateResult.PoolUpdate);

        // Create the initial post version
        await versions.Add(new PostVersion(post.Id, uploader.Id, updateResult.TagDiff.Added, null, post.Rating, post.Source, true, post.ParentId, true));
        
        // Add commentary if present
        if (form.HasCommentary()) {
            await commentaries.CreateOrUpdateAsync(uploader, post.Id, form.OriginalTitle, form.OriginalDescription, form.TranslatedTitle, form.TranslatedDescription);
        }

        return ServiceResult<Post>.Ok(post, PostNoticeBuilder.BuildPostNotice(updateResult.TagDiff.NewTags));
    }
}