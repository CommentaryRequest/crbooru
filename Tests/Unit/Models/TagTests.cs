using CRbooru.Models;

namespace CRbooru.Tests.Unit.Models;

public class TagTests
{
    [Theory]
    [InlineData("touhou", "touhou")]
    [InlineData("hoshino_(blue_archive)", "hoshino")]
    [InlineData("baobhan_sith_(first_ascension)_(fate)", "baobhan sith")]
    public void UnqualifiedDisplayName_Works(string tagName, string unqualified)
    {
        var tag = new Tag(tagName, 0, TagCategory.General, false);
        Assert.Equal(unqualified, tag.UnqualifiedDisplayName());
    }
}