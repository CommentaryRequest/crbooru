using CRbooru.Data;
using CRbooru.Logical;
using CRbooru.Models;
using CRbooru.Models.FormModels;

namespace CRbooru.Services;

public class PostCreateService
{
    private readonly CRbooruContext _context;
    private readonly PostService _posts;
    private readonly ArtistCommentaryService _commentaries;
    private readonly UploadMediaAssetService _uploadMediaAssets;
    private readonly PostUpdateService _postUpdate;
    private readonly PostVersionService _versions;
    private readonly PoolUpdateService _poolUpdate;
    private readonly UploadService _uploads;

    public PostCreateService(CRbooruContext context, PostService posts, ArtistCommentaryService commentaries, UploadMediaAssetService uploadMediaAssets, PostUpdateService postUpdate, PostVersionService versions, PoolUpdateService poolUpdate, UploadService uploads)
    {
        _context = context;
        _posts = posts;
        _commentaries = commentaries;
        _uploadMediaAssets = uploadMediaAssets;
        _postUpdate = postUpdate;
        _versions = versions;
        _poolUpdate = poolUpdate;
        _uploads = uploads;
    }
    
    public async Task<ServiceResult<Post>> CreateAsync(User uploader, NewPostFormModel form)
    {
        // Check if the upload exists and the user can access it
        var upload = await _uploads.Get(form.UploadId);
        if (upload == null) {
            return ServiceResult<Post>.Fail(ServiceStatus.NotFound, $"Upload #{form.UploadId} not found");
        }
        if (!uploader.IsAdmin() && upload.Uploader.Id != uploader.Id) {
            return ServiceResult<Post>.Fail(ServiceStatus.Forbid);
        }
        
        // Check upload media asset existence
        var uma = await _uploadMediaAssets.Get(form.UploadMediaAssetId);
        if (uma == null) {
            return ServiceResult<Post>.Fail(ServiceStatus.NotFound, $"Upload media asset #{form.UploadMediaAssetId} not found");
        }

        var mediaAsset = uma.MediaAsset;

        // Check if the post is a duplicate of an existing post
        var existingPost = await _posts.ByMediaAsset(mediaAsset.Id);
        if (existingPost != null) {
            return ServiceResult<Post>.Fail(ServiceStatus.Duplicate, $"Duplicate of post #{existingPost.Id}", existingPost);
        }
        
        if (form.Parent != null) {
            var parentPost = await _posts.Get((int)form.Parent);
            if (parentPost == null) {
                return ServiceResult<Post>.Fail(ServiceStatus.Invalid, $"Parent post #{form.Parent} not found");
            }
        }

        var tags = TagParser.SplitTags(form.TagString);

        var post = new Post(uploader, mediaAsset, form.Rating, form.Source, form.Parent);
        PostUpdateResult updateResult;
        
        // Apply tags to the post
        try {
            updateResult = await _postUpdate.UpdateTags(post, tags);
        } catch (TagValidationException exc) {
            return ServiceResult<Post>.Fail(ServiceStatus.Invalid, $"Tag validation failed: {exc.Message}");
        }
        
        _context.Posts.Add(post);
        await _context.SaveChangesAsync();

        // Apply pools from the tag box
        await _poolUpdate.UpdatePostPoolsAsync(uploader, post.Id, updateResult.PoolUpdate);

        // Create the initial post version
        await _versions.Add(new PostVersion(post.Id, uploader.Id, updateResult.TagDiff.Added, null, post.Rating, post.Source, true, post.ParentId, true));
        
        // Add commentary if present
        if (form.HasCommentary()) {
            await _commentaries.CreateOrUpdateAsync(uploader, post.Id, form.OriginalTitle, form.OriginalDescription, form.TranslatedTitle, form.TranslatedDescription);
        }

        return ServiceResult<Post>.Ok(post, PostNoticeBuilder.BuildPostNotice(updateResult.TagDiff.NewTags));
    }
}