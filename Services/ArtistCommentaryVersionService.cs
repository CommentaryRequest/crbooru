using CRbooru.Data;
using CRbooru.Logical;
using CRbooru.Models;
using Microsoft.EntityFrameworkCore;

namespace CRbooru.Services;

public class ArtistCommentaryVersionService(CRbooruContext context, ILogger<ArtistCommentaryVersionService> logger)
{
    private IQueryable<ArtistCommentaryVersion> getCommentaryVersions()
    {
        return context.ArtistCommentaryVersions
            .Include(a => a.ArtistCommentary)
            .Include(a => a.Updater);
    }

    public IQueryable<ArtistCommentaryVersion> Query(int? commentaryId, int? updaterId)
    {
        var query = getCommentaryVersions();

        if (commentaryId != null) {
            query = query.Where(a => a.ArtistCommentaryId == commentaryId);
        }
        if (updaterId != null) {
            query = query.Where(a => a.UpdaterId == updaterId);
        }

        return query.OrderByDescending(a => a.Id);
    }

    public async Task<List<ArtistCommentaryVersion>> List(int? commentaryId, int? updaterId)
    {
        var query = Query(commentaryId, updaterId)
            .OrderByDescending(a => a.Id);
        return await query.ToListAsync();
    }

    public async Task AddAsync(ArtistCommentaryVersion version, bool bypassValidation = false)
    {
        var commentary = version.ArtistCommentary;
        if (!bypassValidation && (version.Empty() || (
                version.NewOriginalTitle == commentary.OriginalTitle &&
                version.NewOriginalDescription == commentary.OriginalDescription &&
                version.NewTranslatedTitle == commentary.TranslatedTitle &&
                version.NewTranslatedDescription == commentary.TranslatedDescription
                ))) {
            logger.LogDebug("Attempted to add empty or unchanged artist commentary version to {Commentary}", commentary);
            return;
        }

        var versions = await List(commentary.Id, null);
        if (versions.Any()) {
            var lastVersion = versions[^1];
            if (lastVersion.UpdaterId == version.UpdaterId &&
                DateTime.UtcNow - lastVersion.CreatedAt < TimeSpan.FromHours(1)) {
                ArtistCommentaryVersion mergedVersion =
                    ArtistCommentaryVersionMerger.Merge(lastVersion, version, versions);
                lastVersion.NewOriginalTitle = mergedVersion.NewOriginalTitle;
                lastVersion.OriginalTitleChanged = mergedVersion.OriginalTitleChanged;
                lastVersion.NewOriginalDescription = mergedVersion.NewOriginalDescription;
                lastVersion.OriginalDescriptionChanged = mergedVersion.OriginalDescriptionChanged;
                lastVersion.NewTranslatedTitle = mergedVersion.NewTranslatedTitle;
                lastVersion.TranslatedTitleChanged = mergedVersion.TranslatedTitleChanged;
                lastVersion.NewTranslatedDescription = mergedVersion.NewTranslatedDescription;
                lastVersion.TranslatedDescriptionChanged = mergedVersion.TranslatedDescriptionChanged;
                await context.SaveChangesAsync();
                logger.LogInformation("Merged last artist commentary version for {Commentary}: {LastVersion}", commentary, lastVersion);
                return;
            }
        }

        context.ArtistCommentaryVersions.Add(version);
        logger.LogInformation("Added artist commentary version for {Commentary}: {Version}", commentary, version);

        await context.SaveChangesAsync();
    }
}