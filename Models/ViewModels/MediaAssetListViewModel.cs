namespace CRbooru.Models.ViewModels;

public class MediaAssetListViewModel : PaginatedViewModel
{
    public required IReadOnlyList<MediaAsset> MediaAssets { get; init; }
    public override required PaginationInfo PaginationInfo { get; init; }
    public override Dictionary<string, string> RouteValues { get; init; } = new();
}