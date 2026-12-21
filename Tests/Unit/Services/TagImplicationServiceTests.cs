using CRbooru.Models;
using CRbooru.Services;

namespace CRbooru.Tests.Unit.Services;

public class TagImplicationServiceTests
    : DatabaseLifetime,
      IClassFixture<CustomWebApplicationFactory<Program>>
{
    public TagImplicationServiceTests(CustomWebApplicationFactory<Program> factory) : base(factory)
    {
    }

    [Fact]
    public async Task AddAsync_ValidImplication_AddsImplicationToDatabase()
    {
        using var scope = CreateScope();
        var tagService = GetService<TagService>(scope);
        var tagImplications = GetService<TagImplicationService>(scope);

        var tags = await tagService.ResolveTags(["a", "b"]);

        var result = await tagImplications.AddAsync(tags.ElementAt(0), tags.ElementAt(1)); // imply a -> b
        if (!result.Success) {
            Assert.Fail(result.Message);
        }

        var implication = result.Value!;
        Assert.Equal(tags.ElementAt(0).Id, implication.Antecedent.Id);
        Assert.Equal(tags.ElementAt(1).Id, implication.Consequent.Id);
    }

    [Fact]
    public async Task AddAsync_SameTag_Fails()
    {
        using var scope = CreateScope();
        var tagService = GetService<TagService>(scope);
        var tagImplications = GetService<TagImplicationService>(scope);

        var tag = (await tagService.ResolveTags(["a"])).ElementAt(0);

        var result = await tagImplications.AddAsync(tag, tag); // imply a -> a
        Assert.False(result.Success);
    }

    [Fact]
    public async Task AddAsync_DifferentCategory_Fails()
    {
        using var scope = CreateScope();
        var tagService = GetService<TagService>(scope);
        var tagImplications = GetService<TagImplicationService>(scope);

        var tags = await tagService.ResolveTags(["char:touhou", "copy:bkub"]);

        var result = await tagImplications.AddAsync(tags.ElementAt(0), tags.ElementAt(1));
        Assert.False(result.Success);
    }

    [Fact]
    public async Task AddAsync_DuplicateImplication_Fails()
    {
        using var scope = CreateScope();
        var tagService = GetService<TagService>(scope);
        var tagImplications = GetService<TagImplicationService>(scope);

        var tags = await tagService.ResolveTags(["1girl", "solo"]);
        await tagImplications.AddAsync(tags.ElementAt(0), tags.ElementAt(1)); // imply 1girl -> solo

        var result = await tagImplications.AddAsync(tags.ElementAt(0), tags.ElementAt(1));
        Assert.False(result.Success);
    }

    [Fact]
    public async Task AddAsync_LoopedImplication_Fails()
    {
        using var scope = CreateScope();
        var tagService = GetService<TagService>(scope);
        var tagImplications = GetService<TagImplicationService>(scope);

        var tags = await tagService.ResolveTags(["1girl", "solo", "blonde_hair"]);
        
        // No implications yet, anything valid works
        await tagImplications.AddAsync(tags.ElementAt(0), tags.ElementAt(1)); // imply 1girl -> solo
        
        // Can't imply the other way with the above implication present
        var result1 = await tagImplications.AddAsync(tags.ElementAt(1), tags.ElementAt(0)); // imply solo -> 1girl
        Assert.False(result1.Success);
        
        // Can't create a transitively looped implication
        await tagImplications.AddAsync(tags.ElementAt(1), tags.ElementAt(2)); // imply solo -> blonde_hair
        var result2 = await tagImplications.AddAsync(tags.ElementAt(2), tags.ElementAt(0)); // imply blonde_hair -> 1girl
        Assert.False(result2.Success);
    }
}
