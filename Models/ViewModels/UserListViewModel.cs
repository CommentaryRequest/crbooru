namespace CRbooru.Models.ViewModels;

public class UserListViewModel : PaginatedViewModel
{
    public required IReadOnlyList<User> Users { get; init; }
    public override required PaginationInfo PaginationInfo { get; init; }
    public override Dictionary<string, string> RouteValues { get; init; } = new();
}