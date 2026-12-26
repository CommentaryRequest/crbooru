namespace CRbooru.Models;

public class ArtistCommentaryVersion
{
    public int Id { get; set; }
    public int UpdaterId { get; set; }
    public User Updater { get; set; } = null!;
    public int ArtistCommentaryId { get; set; }
    public ArtistCommentary ArtistCommentary { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public string? NewOriginalTitle { get; set; }
    public bool OriginalTitleChanged { get; set; }
    public string? NewOriginalDescription { get; set; }
    public bool OriginalDescriptionChanged { get; set; }
    public string? NewTranslatedTitle { get; set; }
    public bool TranslatedTitleChanged { get; set; }
    public string? NewTranslatedDescription { get; set; }
    public bool TranslatedDescriptionChanged { get; set; }

    public ArtistCommentaryVersion()
    {
    }

    public ArtistCommentaryVersion(ArtistCommentaryVersion other)
    {
        UpdaterId = other.UpdaterId;
        ArtistCommentaryId = other.ArtistCommentaryId;
        NewOriginalTitle = other.NewOriginalTitle;
        OriginalTitleChanged = other.OriginalTitleChanged;
        NewOriginalDescription = other.NewOriginalDescription;
        OriginalDescriptionChanged = other.OriginalDescriptionChanged;
        NewTranslatedTitle = other.NewTranslatedTitle;
        TranslatedTitleChanged = other.TranslatedTitleChanged;
        NewTranslatedDescription = other.NewTranslatedDescription;
        TranslatedDescriptionChanged = other.TranslatedDescriptionChanged;
    }

    public bool Empty() =>
        !OriginalTitleChanged &&
        !OriginalDescriptionChanged &&
        !TranslatedTitleChanged &&
        !TranslatedDescriptionChanged;
    
    public override string ToString() => $"Artist commentary version #{Id} (updater: {Updater})";
}