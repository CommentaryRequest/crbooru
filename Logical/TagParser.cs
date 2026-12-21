using CRbooru.Models;
using System.Text;

namespace CRbooru.Logical;

public class TagValidationException : Exception
{
    public TagValidationException(string message) : base(message)
    {
    }
}

public enum MetaTagType
{
    Rating,
    Source,
    Parent,
    Pool
}

public record MetaTag(MetaTagType Type, string Value);

public static class TagParser
{
    private static readonly Dictionary<TagCategory, string[]> CategoryPrefixes = new() {
        [TagCategory.General] = ["general:", "gen:"],
        [TagCategory.Artist] = ["artist:", "art:"],
        [TagCategory.Character] = ["character:", "char:"],
        [TagCategory.Copyright] = ["copyright:", "copy:"],
        [TagCategory.Meta] = ["meta:"]
    };

    private static readonly Dictionary<string, MetaTagType> MetaTagPrefixes = new() {
        ["rating:"] = MetaTagType.Rating,
        ["source:"] = MetaTagType.Source,
        ["parent:"] = MetaTagType.Parent,
        ["pool:"] = MetaTagType.Pool
    };

    private static readonly Dictionary<char, PostRating> RatingMap = new() {
        ['g'] = PostRating.General,
        ['s'] = PostRating.Sensitive,
        ['q'] = PostRating.Questionable,
        ['e'] = PostRating.Explicit
    };

    private static void addTags(StringBuilder sb, IEnumerable<Tag> tags)
    {
        foreach (var tag in tags) {
            sb.Append($"{tag.Name} ");
        }
        sb.AppendLine();
    }

    public static string BuildTagString(ICollection<Tag> tags)
    {
        IEnumerable<Tag> artistTags = tags.Where(tag => tag.Category == TagCategory.Artist);
        IEnumerable<Tag> metaTags = tags.Where(tag => tag.Category == TagCategory.Meta);
        IEnumerable<Tag> copyrightTags = tags.Where(tag => tag.Category == TagCategory.Copyright);
        IEnumerable<Tag> characterTags = tags.Where(tag => tag.Category == TagCategory.Character);
        IEnumerable<Tag> generalTags = tags.Where(tag => tag.Category == TagCategory.General);

        var sb = new StringBuilder();

        if (artistTags.Count() != 0) {
            addTags(sb, artistTags);
        }
        if (metaTags.Count() != 0) {
            addTags(sb, metaTags);
        }
        if (copyrightTags.Count() != 0) {
            addTags(sb, copyrightTags);
        }
        if (characterTags.Count() != 0) {
            addTags(sb, characterTags);
        }
        if (generalTags.Count() != 0) {
            addTags(sb, generalTags);
        }

        return sb.ToString();
    }

    public static string[] SplitTags(string? tagString)
    {
        if (tagString == null) {
            return new string[]{};
        }
        return tagString.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    public static (TagCategory, string)? GetCategoryOverride(string tag)
    {
        foreach (var (category, prefixes) in CategoryPrefixes) {
            var prefix = prefixes.FirstOrDefault(p => tag.StartsWith(p, StringComparison.OrdinalIgnoreCase));

            if (prefix == null) {
                continue;
            }

            return (category, tag[prefix.Length..]);
        }
        return null;
    }

    public static PostRating? ParseRatingValue(string value)
    {
        if (RatingMap.TryGetValue(char.ToLower(value[0]), out PostRating rating)) {
            return rating;
        }

        return null;
    }

    public static void ValidateTagName(string tag)
    {
        if (tag.StartsWith('_') || tag.EndsWith('_')) {
            throw new TagValidationException($"'{tag}' may not begin or end with an underscore");
        }

        if (tag.Contains("__")) {
            throw new TagValidationException($"'{tag}' may not contain consecutive underscores");
        }
    }

    public static MetaTag? ParseMetaTag(string tag)
    {
        var prefix = MetaTagPrefixes.Keys.FirstOrDefault(p => tag.StartsWith(p, StringComparison.OrdinalIgnoreCase));
        if (prefix == null) {
            return null;
        }

        var type = MetaTagPrefixes[prefix];
        var value = tag[prefix.Length..];
        return new MetaTag(type, value);
    }
}
