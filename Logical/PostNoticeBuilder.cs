namespace CRbooru.Logical;

public static class PostNoticeBuilder
{
    public static string? BuildPostNotice(string[]? newTags)
    {
        if (newTags == null) {
            return null;
        }

        var newTagCount = newTags.Length;
        char? plural = newTagCount == 1 ? null : 's';
        return $"Created {newTagCount} new tag{plural}: {string.Join(", ", newTags)}";
    }
}