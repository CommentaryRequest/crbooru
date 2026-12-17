namespace CRbooru.Models.ViewModels;

public abstract class PaginatedViewModel
{
    public const int DEFAULT_PAGE_LIMIT = 20;
    public const int MAX_PAGE_LIMIT = 1000;
    public abstract PaginationInfo PaginationInfo { get; init; }
    public abstract Dictionary<string, string> RouteValues { get; init; }

    public void SetOptionalRouteValue<T>(string key, T? value)
    {
        if (value != null) {
            RouteValues[key] = value.ToString()!;
        }
    }
}