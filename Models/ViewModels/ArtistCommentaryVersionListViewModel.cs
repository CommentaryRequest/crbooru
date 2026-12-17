namespace CRbooru.Models.ViewModels;

public class ArtistCommentaryVersionListViewModel : PaginatedViewModel
{
    public required IReadOnlyList<ArtistCommentaryVersion> ArtistCommentaryVersions { get; init; }
    public int? PostId { get; set; }
    public User? Updater { get; set; }
    public override required PaginationInfo PaginationInfo { get; init; }
    public override Dictionary<string, string> RouteValues { get; init; } = new();
}