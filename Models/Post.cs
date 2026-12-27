namespace CRbooru.Models;

public enum PostRating : byte
{
    General,
    Sensitive,
    Questionable,
    Explicit
}

public class Post
{
    public int Id { get; init; }
    public User Uploader { get; private set; }
    public MediaAsset MediaAsset { get; init; }
    public int MediaAssetId { get; init; }
    public ICollection<Tag> Tags { get; set; } = [];
    public PostRating Rating { get; set; }
    public string? Source { get; set; }
    public int? ParentId { get; set; }
    public Post? Parent { get; init; }
    public ICollection<Post> Children { get; init; } = [];
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
    public ArtistCommentary? Commentary { get; init; }

#pragma warning disable CS8618
    private Post()
#pragma warning restore CS8618
    {
    }

    public Post(User uploader, MediaAsset mediaAsset, PostRating rating, string? source, int? parentId)
    {
        Uploader = uploader;
        MediaAsset = mediaAsset;
        Tags = new List<Tag>();
        Rating = rating;
        Source = source;
        ParentId = parentId;
    }

    public override string ToString() => $"Post #{Id} (uploader: {Uploader}; asset: {MediaAsset}; {Tags.Count} tags; rating: {Rating}; source: {Source ?? "<none>"}; parent: post #{(ParentId == null ? "<none>" : ParentId)})";
}
