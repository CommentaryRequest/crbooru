using System.Text.RegularExpressions;

namespace CRbooru.Models;

public enum TagCategory : byte
{
    General = 1,
    Artist = 2,
    Character = 3,
    Copyright = 4,
    Meta = 5
}

public class Tag(string name, int postCount, TagCategory category, bool isDeprecated)
{
    public int Id { get; init; }
    public string Name { get; init; } = name;
    public int PostCount { get; set; } = postCount;
    public TagCategory Category { get; set; } = category;
    public bool IsDeprecated { get; init; } = isDeprecated;

    public string DisplayName()
    {
        return string.Join(' ', Name.Split("_"));
    }

    public string UnqualifiedDisplayName()
    {
        var pattern = $"{Regex.Escape("(")}.*{Regex.Escape(")")}";
        var unqualifiedName = Regex.Replace(Name, pattern, "");
        return string.Join(' ', unqualifiedName.Split("_"));
    }

    public override string ToString()
    {
        return $"{Category} Tag #{Id} '{Name}' ({PostCount} posts, depreacted: {IsDeprecated})";
    }
}
