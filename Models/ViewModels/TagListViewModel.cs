namespace CRbooru.Models.ViewModels;

public class TagListViewModel : PaginatedViewModel
{
    public required IReadOnlyList<Tag> Tags { get; init; }
    
    public override required PaginationInfo PaginationInfo { get; init; }
    public override Dictionary<string, string> RouteValues { get; init; } = new();
}