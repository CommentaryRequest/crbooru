namespace CRbooru.Models.ViewModels;

public class UploadListViewModel : PaginatedViewModel
{
    public required IReadOnlyList<Upload> Uploads { get; init; }
    public override required PaginationInfo PaginationInfo { get; init; }
    public override Dictionary<string, string> RouteValues { get; init; } = new();
    public required bool? IsPosted { get; init; }
    public required int? UserId { get; init; }
}