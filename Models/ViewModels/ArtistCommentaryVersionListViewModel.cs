namespace CRbooru.Models.ViewModels;

public class ArtistCommentaryVersionListViewModel : IPaginatedViewModel
{
    public required List<ArtistCommentaryVersion> ArtistCommentaryVersions { get; init; }
    public int? PostId { get; set; }
    public User? Updater { get; set; }
    public required PaginationInfo PaginationInfo { get; init; }
    public Dictionary<string, string> RouteValues { get; init; } = new();
}