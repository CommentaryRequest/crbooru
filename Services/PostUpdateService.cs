using CRbooru.Data;
using CRbooru.Models;
using CRbooru.Logical;

namespace CRbooru.Services;

public record PoolUpdate(
    List<int> PoolIds,
    bool ClearPools
);

public record MetaTagResult(
    List<string> ConsumedMetaTags,
    PoolUpdate PoolUpdate
);

public record TagDiff(
    string[]? Added,
    string[]? Removed,
    string[]? NewTags
);

public record PostUpdateResult(
    TagDiff TagDiff,
    PoolUpdate PoolUpdate
);

public class PostUpdateService
{
    private readonly CRbooruContext _context;
    private readonly TagService _tags;
    private readonly TagImplicationService _tagImplications;
    private readonly ILogger<PostUpdateService> _logger;

    public PostUpdateService(CRbooruContext context, TagService tags, TagImplicationService tagImplications, UserService _users, ILogger<PostUpdateService> logger)
    {
        _context = context;
        _tags = tags;
        _tagImplications = tagImplications;
        _logger = logger;
    }

    private MetaTagResult applyMetaTags(Post post, IEnumerable<string> tagList)
    {
        var metaTags = new List<string>();
        var pools = new List<int>();
        bool clearPools = false;

        foreach (var tag in tagList) {
            var metaTag = TagParser.ParseMetaTag(tag);
            if (metaTag == null) {
                continue;
            }
            metaTags.Add(tag);

            switch (metaTag.Type) {
                case MetaTagType.Rating:
                    post.Rating = TagParser.ParseRatingValue(metaTag.Value) ?? post.Rating;
                    break;
                case MetaTagType.Source:
                    post.Source = string.IsNullOrWhiteSpace(metaTag.Value) || metaTag.Value == "none" ? null : metaTag.Value;
                    break;
                case MetaTagType.Parent:
                    if (metaTag.Value == "none") {
                        post.ParentId = null;
                    } else if (int.TryParse(metaTag.Value, out int parent)) {
                        post.ParentId = parent;
                    }
                    break;
                case MetaTagType.Pool:
                    if (metaTag.Value == "none") {
                        clearPools = true;
                    } else if (int.TryParse(metaTag.Value, out int poolId)) {
                        pools.Add(poolId);
                    }
                    break;
            }
        }

        return new(metaTags, new(pools, clearPools));
    }

    // Does not account for meta tags
    public async Task<TagDiff> UpdateTags(Post post, IEnumerable<string> addedTagNames, IEnumerable<string> removedTagNames)
    {
        var postTagNames = post.Tags.Select(tag => tag.Name);
        addedTagNames = addedTagNames.Select(tag => tag.ToLowerInvariant()).Except(postTagNames);
        removedTagNames = removedTagNames.Select(tag => tag.ToLowerInvariant()).Where(tag => postTagNames.Contains(tag));

        var addedTags = (await _tags.ResolveTags(addedTagNames)).ToList();
        var removedTags = (await _tags.ResolveTags(removedTagNames)).ToList();
        List<Tag> newTags = [];

        foreach (var tag in addedTagNames.Concat(removedTagNames)) {
            TagParser.ValidateTagName(tag);
        }

        var addedQueue = new Queue<Tag>(addedTags);
        var addedProcessed = new HashSet<int>();
        while (addedQueue.TryDequeue(out var tag)) {
            if (!addedProcessed.Add(tag.Id)) {
                continue;
            }

            tag.PostCount++;
            if (tag.PostCount == 1) {
                newTags.Add(tag);
            }

            var implications = await _tagImplications.ByAntecedent(tag.Id);
            foreach (var implication in implications) {
                var consequent = implication.Consequent;
                if (post.Tags.Contains(consequent)) {
                    continue;
                }
                addedTags.Add(consequent);
                addedQueue.Enqueue(consequent);
            }
        }

        var removedQueue = new Queue<Tag>(removedTags);
        var removedProcessed = new HashSet<int>();
        while (removedQueue.TryDequeue(out var tag)) {
            if (!removedProcessed.Add(tag.Id)) {
                continue;
            }

            var implications = await _tagImplications.ByConsequent(tag.Id);
            if (implications.Count != 0) {
                var canRemove = true;
                foreach (var implication in implications) {
                    var antecedent = implication.Antecedent;
                    if (post.Tags.Contains(antecedent) && !removedTags.Contains(antecedent)) {
                        canRemove = false;
                        break;
                    }
                }
                if (!canRemove) {
                    removedTags.Remove(tag);
                    removedTagNames = removedTagNames.Where(n => n != tag.Name);
                    continue;
                }
            }
        }

        foreach (var tag in removedTags) {
            tag.PostCount--;
        }

        newTags = newTags.Where(t => !removedTags.Contains(t)).ToList();

        post.Tags = post.Tags.Concat(addedTags).ToList();
        post.Tags = post.Tags.Where(tag => !removedTagNames.Contains(tag.Name)).ToList();

        // If there are no tags left, add tagme.
        if (post.Tags.Count() == 0) {
            post.Tags = await _tags.ResolveTags(["tagme"]);
            post.Tags.ElementAt(0).PostCount++;
        }

        await _context.SaveChangesAsync();

        return new(
            addedTags.Count == 0 ? null : addedTags.Select(t => t.Name).ToArray(),
            removedTags.Count == 0 ? null : removedTags.Select(t => t.Name).ToArray(),
            newTags.Count == 0 ? null : newTags.Select(t => t.Name).ToArray()
        );
    }

    public async Task<PostUpdateResult> UpdateTags(Post post, IEnumerable<string> tagList)
    {
        tagList = tagList.Select(tag => tag.ToLowerInvariant());
        var metaTagResult = applyMetaTags(post, tagList);
        tagList = tagList.Except(metaTagResult.ConsumedMetaTags);

        var positiveTags = await _tags.ResolveTags(
            tagList.Where(tag => !tag.StartsWith('-'))
        );

        var negatedTags = await _tags.ResolveTags(
            tagList.Where(tag => tag.StartsWith('-'))
                .Select(tag => tag[1..])
                .Where(tag => tagList.Contains(tag)),
            false
        );

        var negatedTagIds = negatedTags.Select(tag => tag.Id).ToHashSet();

        var newTags = positiveTags
            .Where(tag => !negatedTagIds.Contains(tag.Id))
            .Select(tag => tag.Name)
            .ToList();

        var currentTags = post.Tags.Select(tag => tag.Name).AsEnumerable();
        var removedTags = currentTags.Except(newTags);
        var addedTags = newTags.Except(currentTags).Except(removedTags).ToList();
        
        return new(
            await UpdateTags(post, addedTags, removedTags),
            metaTagResult.PoolUpdate
        );
    }
}
