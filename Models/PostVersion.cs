namespace CRbooru.Models;

public class PostVersion
{
    // ReSharper disable once UnusedAutoPropertyAccessor.Global
    public int Id { get; init; }
    public int PostId { get; set; }
    public Post Post { get; set; } = null!;
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public int Number { get; set; }
    public string[]? AddedTags { get; set; }
    public string[]? RemovedTags { get; set; }
    public PostRating? NewRating { get; set; }
    public string? NewSource { get; set; }
    public bool SourceChanged { get; set; }
    public int? NewParent { get; set; }
    public bool ParentChanged { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public PostVersion(int postId, int userId, string[]? addedTags, string[]? removedTags, PostRating? newRating, string? newSource, bool sourceChanged, int? newParent, bool parentChanged)
    {
        PostId = postId;
        UserId = userId;
        AddedTags = addedTags;
        RemovedTags = removedTags;
        NewRating = newRating;
        NewSource = newSource;
        SourceChanged = sourceChanged;
        NewParent = newParent;
        ParentChanged = parentChanged;
    }

    public PostVersion(int postId, int userId, int number, string[]? addedTags, string[]? removedTags, PostRating? newRating, string? newSource, bool sourceChanged, int? newParent, bool parentChanged) : this(postId, userId, addedTags, removedTags, newRating, newSource, sourceChanged, newParent, parentChanged)
    {
        Number = number;
    }

    public PostVersion(PostVersion other)
    {
        PostId = other.PostId;
        Post = other.Post;
        UserId = other.UserId;
        User = other.User;
        AddedTags = (string[]?)other.AddedTags?.Clone();
        RemovedTags = (string[]?)other.RemovedTags?.Clone();
        NewRating = other.NewRating;
        NewSource = other.NewSource;
        SourceChanged = other.SourceChanged;
        NewParent = other.NewParent;
        ParentChanged = other.ParentChanged;
    }

    public bool IsEmpty()
    {
        return AddedTags == null
            && RemovedTags == null
            && NewRating == null
            && !SourceChanged
            && !ParentChanged;
    }
}
