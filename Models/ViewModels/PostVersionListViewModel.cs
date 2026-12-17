namespace CRbooru.Models.ViewModels;

public class PostVersionListViewModel : PaginatedViewModel
{
    public required IReadOnlyList<PostVersion> Versions { get; init; }
    public int? PostId { get; init; }
    public User? User { get; init; }
    public override required PaginationInfo PaginationInfo { get; init; }
    public override Dictionary<string, string> RouteValues { get; init; } = new();
}