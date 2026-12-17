namespace CRbooru.Models.ViewModels;

public class PoolListViewModel : PaginatedViewModel
{
    public required IReadOnlyList<Pool> Pools { get; init; }
    public override required PaginationInfo PaginationInfo { get; init; }
    public override Dictionary<string, string> RouteValues { get; init; } = new();
}