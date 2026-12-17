using Microsoft.EntityFrameworkCore;
using CRbooru.Data;
using CRbooru.Models;
using CRbooru.Logical;
using CRbooru.Models.FormModels;
using CRbooru.Models.ViewModels;

namespace CRbooru.Services;

public record TagDiff(string[]? Added, string[]? Removed);

public class PostService
{
    private readonly CRbooruContext _context;
    private readonly UploadMediaAssetService _uploadMediaAssets;
    private readonly PostVersionService _versions;
    private readonly PostUpdateService _postUpdate;
    private readonly PoolUpdateService _poolUpdate;
    private readonly UserService _users;

    public PostService(CRbooruContext context, UploadMediaAssetService uploadMediaAssets, PostVersionService versions, PostUpdateService postUpdate, PoolUpdateService poolUpdate, UserService users)
    {
        _context = context;
        _uploadMediaAssets = uploadMediaAssets;
        _versions = versions;
        _postUpdate = postUpdate;
        _poolUpdate = poolUpdate;
        _users = users;
    }

    public IQueryable<Post> Query()
    {
        return _context.Posts
            .AsSplitQuery()
            .Include(p => p.Tags.OrderBy(tag => tag.Name))
            .Include(p => p.MediaAsset)
            .Include(p => p.Uploader)
            .Include(p => p.Children)
            .Include(p => p.Parent);
    }

    public IQueryable<Post> QueryFamily()
    {
        return _context.Posts
            .AsSplitQuery()
            .Include(p => p.Tags.OrderBy(tag => tag.Name))
            .Include(p => p.MediaAsset)
            .Include(p => p.Uploader)
            .Include(p => p.Children)
                .ThenInclude(p => p.Tags.OrderBy(tag => tag.Name))
            .Include(p => p.Children)
                .ThenInclude(p => p.MediaAsset)
            .Include(p => p.Children)
                .ThenInclude(p => p.Uploader)
            .Include(p => p.Children)
                .ThenInclude(p => p.Children)
            .Include(p => p.Parent)
                .ThenInclude(p => p!.Tags.OrderBy(tag => tag.Name))
            .Include(p => p.Parent)
                .ThenInclude(p => p!.MediaAsset)
            .Include(p => p.Parent)
                .ThenInclude(p => p!.Uploader)
            .Include(p => p.Parent)
                .ThenInclude(p => p!.Children)
                    .ThenInclude(p => p.Tags.OrderBy(tag => tag.Name))
            .Include(p => p.Parent)
                .ThenInclude(p => p!.Children)
                    .ThenInclude(p => p.MediaAsset)
            .Include(p => p.Parent)
                .ThenInclude(p => p!.Children)
                    .ThenInclude(p => p.Uploader);
    }

    public async Task<Post?> Get(int id)
    {
        return await Query().FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<Post?> GetFamily(int id)
    {
        return await QueryFamily().FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<Post?> ByMediaAsset(int assetId)
    {
        return await Query().FirstOrDefaultAsync(p => p.MediaAsset.Id == assetId);
    }

    public IQueryable<Post> ByUser(int userId)
    {
        return Query().Where(p => p.Uploader.Id == userId);
    }

    public (IQueryable<Post>, int) QuerySearch(List<SearchTerm> terms)
    {
        var limit = PaginatedViewModel.DEFAULT_PAGE_LIMIT;
        var posts = Query();
        foreach (var term in terms) {
            switch (term.Type) {
                case SearchTermType.Tag:
                    posts = term.IsNegated
                        ? posts.Where(p => p.Tags.All(t => t.Name != term.Value))
                        : posts.Where(p => p.Tags.Any(t => t.Name == term.Value));
                    break;
                case SearchTermType.Rating:
                    var rating = TagParser.ParseRatingValue(term.Value);
                    if (rating != null) {
                        posts = term.IsNegated
                            ? posts.Where(p => p.Rating != rating)
                            : posts.Where(p => p.Rating == rating);
                    }
                    break;
                case SearchTermType.Id:
                    var range = QueryParser.ParseIdRange(term.Value);
                    if (range != null) {
                        posts = term.IsNegated
                            ? posts.Where(p => !(
                                    (range.Min == null || p.Id >= range.Min) &&
                                    (range.Max == null || p.Id <= range.Max)
                                ))
                            : posts.Where(p => (
                                    (range.Min == null || p.Id >= range.Min) &&
                                    (range.Max == null || p.Id <= range.Max)
                                ));
                    } else if (int.TryParse(term.Value, out int id)) {
                        posts = term.IsNegated
                            ? posts.Where(p => p.Id != id)
                            : posts.Where(p => p.Id == id);
                    }
                    break;
                case SearchTermType.User:
                    posts = term.IsNegated
                        ? posts.Where(p => p.Uploader.Name != term.Value)
                        : posts.Where(p => p.Uploader.Name == term.Value);
                    break;
                case SearchTermType.Limit:
                    if (int.TryParse(term.Value, out int l)) {
                        limit = l;
                    }
                    break;
                case SearchTermType.Parent:
                    if (term.Value == "none") {
                        posts = term.IsNegated
                            ? posts.Where(p => p.ParentId != null)
                            : posts.Where(p => p.ParentId == null);
                    } else if (term.Value == "any") {
                        posts = term.IsNegated
                            ? posts.Where(p => p.ParentId == null)
                            : posts.Where(p => p.ParentId != null);
                    } else if (int.TryParse(term.Value, out int parent)) {
                        posts = term.IsNegated
                            ? posts.Where(p => p.ParentId != parent && p.Id != parent)
                            : posts.Where(p => p.ParentId == parent || p.Id == parent);
                    }
                    break;
                case SearchTermType.Child:
                    if (term.Value == "none") {
                        posts = term.IsNegated
                            ? posts.Where(p => p.Children.Any())
                            : posts.Where(p => !p.Children.Any());
                    } else if (term.Value == "any") {
                        posts = term.IsNegated
                            ? posts.Where(p => !p.Children.Any())
                            : posts.Where(p => p.Children.Any());
                    }
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
        return (posts
            .OrderByDescending(p => p.Id), limit);
    }

    public async Task<ServiceResult> EditAsync(User editor, Post post, PostFormModel form)
    {
        PostRating? oldRating = post.Rating;
        string? oldSource = post.Source;
        int? oldParent = post.ParentId;

        // Apply form fields
        post.Rating = form.Rating;
        post.Source = form.Source;
        post.ParentId = form.Parent;

        // Update the post
        PostUpdateResult postUpdate;
        try {
            postUpdate = await _postUpdate.UpdateTags(post, TagParser.SplitTags(form.TagString));
        } catch (TagValidationException exc) {
            return ServiceResult.Fail(ServiceStatus.Invalid, $"Tag validation failed: {exc.Message}");
        }

        if (post.ParentId == post.Id) {
            post.ParentId = null;
        }

        await _context.SaveChangesAsync();

        await _poolUpdate.UpdatePostPoolsAsync(editor, post.Id, postUpdate.PoolUpdate);

        // Create a new post version
        await _versions.Add(
            new PostVersion(
                post.Id,
                editor.Id,
                postUpdate.TagDiff.Added,
                postUpdate.TagDiff.Removed,
                oldRating == post.Rating ? null : post.Rating,
                oldSource == post.Source ? null : post.Source,
                oldSource != post.Source,
                oldParent == post.ParentId ? null : post.ParentId,
                oldParent != post.ParentId
            )
        );

        return ServiceResult.Ok();
    }

    public async Task UpdateImplicationsAsync(TagImplication implication)
    {
        var user = await _users.GetSystemUserAsync();
        var antecedent = implication.Antecedent;
        var consequent = implication.Consequent;

        var query = Query().Where(p => p.Tags.Contains(antecedent));
        await foreach (var post in query.AsAsyncEnumerable()) {
            var diff = await _postUpdate.UpdateTags(post, [consequent.Name], []);
            await _versions.Add(
                new PostVersion(
                    post.Id,
                    user.Id,
                    diff.Added,
                    diff.Removed,
                    null, null, false, null, false
                )
            );
        }
    }

    public async Task<Post> CreateAsync(User uploader, PostFormModel form)
    {
        var uma = await _uploadMediaAssets.Get(form.UploadMediaAssetId);
        if (uma == null) {
            throw new ArgumentException($"Upload media asset #{form.UploadMediaAssetId} not found");
        }

        var mediaAsset = uma.MediaAsset;
        
        if (form.Parent != null) {
            var parentPost = await Get((int)form.Parent);
            if (parentPost == null) {
                throw new ArgumentException($"Parent post #{form.Parent} not found");
            }
        }

        string[] tags = TagParser.SplitTags(form.TagString);

        Post post = new Post(uploader, mediaAsset, form.Rating, form.Source, form.Parent);
        PostUpdateResult updateResult = await _postUpdate.UpdateTags(post, tags);
        _context.Posts.Add(post);

        await _context.SaveChangesAsync();

        await _poolUpdate.UpdatePostPoolsAsync(uploader, post.Id, updateResult.PoolUpdate);

        await _versions.Add(new PostVersion(post.Id, uploader.Id, updateResult.TagDiff.Added, null, post.Rating, post.Source, true, post.ParentId, true));

        return post;
    }
}
