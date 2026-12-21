namespace CRbooru.Models.ViewModels;

public class PostListViewModel : PaginatedViewModel
{
    public required IReadOnlyList<Post> Posts { get; init; }
    public required string SearchQuery { get; init; } = "";
    public required IEnumerable<Tag> RelatedTags { get; init; }
    public override required PaginationInfo PaginationInfo { get; init; }
    public override required Dictionary<string, string> RouteValues { get; init; }
}