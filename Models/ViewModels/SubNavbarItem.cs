namespace CRbooru.Models.ViewModels;

public record SubNavbarItem(string Label, string Controller, string Action, Dictionary<string, string>? RouteValues = null)
{
    public Dictionary<string, string> GetRouteValues => RouteValues ?? new();
}