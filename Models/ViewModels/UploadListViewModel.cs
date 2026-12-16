namespace CRbooru.Models.ViewModels;

public class UploadListViewModel : IPaginatedViewModel
{
    public required List<Upload> Uploads { get; init; }
    public required PaginationInfo PaginationInfo { get; init; }
    public required Dictionary<string, string> RouteValues { get; init; }
}