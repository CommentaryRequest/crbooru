namespace CRbooru.Models.ViewModels;

public class TagImplicationListViewModel : PaginatedViewModel
{
    public required IReadOnlyList<TagImplication> TagImplications { get; init; }
    public override required PaginationInfo PaginationInfo { get; init; }
    public override Dictionary<string, string> RouteValues { get; init; } = new();
}