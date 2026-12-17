namespace CRbooru.Models.ViewModels;

public class PoolVersionListViewModel : PaginatedViewModel
{
    public required IReadOnlyList<PoolVersion> Versions { get; init; }
    public Pool? Pool { get; init; }
    public User? User { get; init; }
    public override required PaginationInfo PaginationInfo { get; init; }
    public override Dictionary<string, string> RouteValues { get; init; } = new();
}
