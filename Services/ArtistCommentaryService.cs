using CRbooru.Data;
using CRbooru.Extensions;
using CRbooru.Models;
using Microsoft.EntityFrameworkCore;

namespace CRbooru.Services;

public class ArtistCommentaryService(CRbooruContext context, PostService posts, ArtistCommentaryVersionService versions, ILogger<ArtistCommentaryService> logger)
{
    public IQueryable<ArtistCommentary> Query()
    {
        return context.ArtistCommentaries
            .OrderByDescending(c => c.Id);
    }

    public async Task<ArtistCommentary?> ByPost(int postId)
    {
        return await Query().FirstOrDefaultAsync(c => c.PostId == postId);
    }
    
    public async Task<ServiceResult> CreateOrUpdateAsync(User user, int postId, string? originalTitle, string? originalDescription, string? translatedTitle, string? translatedDescription)
    {
        var commentary = await ByPost(postId);
        if (commentary == null) {
            var post = await posts.Get(postId);
            if (post == null) {
                var result = ServiceResult.Fail(ServiceStatus.NotFound, $"Post #{postId} does not exist");
                logger.LogServiceResult(result, "Create artist commentary");
                return result;
            }

            commentary = new ArtistCommentary {
                PostId = postId,
                Post = post,
                OriginalTitle = originalTitle,
                OriginalDescription = originalDescription,
                TranslatedTitle = translatedTitle,
                TranslatedDescription = translatedDescription
            };
            context.ArtistCommentaries.Add(commentary);

            var version = new ArtistCommentaryVersion {
                ArtistCommentary = commentary,
                ArtistCommentaryId = commentary.Id,
                UpdaterId = user.Id,
                NewOriginalTitle = originalTitle,
                OriginalTitleChanged = true,
                NewOriginalDescription = originalDescription,
                OriginalDescriptionChanged = true,
                NewTranslatedTitle = translatedTitle,
                TranslatedTitleChanged = true,
                NewTranslatedDescription = translatedDescription,
                TranslatedDescriptionChanged = true
            };
            await versions.AddAsync(version, true);
            
            logger.LogInformation("Created new artist commentary for post #{PostId}: {Commentary}", postId, commentary);
        } else {
            bool originalTitleChanged = commentary.OriginalTitle != originalTitle;
            bool originalDescriptionChanged = commentary.OriginalDescription != originalDescription;
            bool translatedTitleChanged = commentary.TranslatedTitle != translatedTitle;
            bool translatedDescriptionChanged = commentary.TranslatedDescription != translatedDescription;
            
            commentary.OriginalTitle = originalTitle;
            commentary.OriginalDescription = originalDescription;
            commentary.TranslatedTitle = translatedTitle;
            commentary.TranslatedDescription = translatedDescription;
            
            var version = new ArtistCommentaryVersion {
                ArtistCommentary = commentary,
                ArtistCommentaryId = commentary.Id,
                UpdaterId = user.Id,
                NewOriginalTitle = originalTitleChanged ? originalTitle : null,
                OriginalTitleChanged = originalTitleChanged,
                NewOriginalDescription = originalDescriptionChanged ? originalDescription : null,
                OriginalDescriptionChanged = originalDescriptionChanged,
                NewTranslatedTitle = translatedTitleChanged ? translatedTitle : null,
                TranslatedTitleChanged = translatedTitleChanged,
                NewTranslatedDescription = translatedDescriptionChanged ? translatedDescription : null,
                TranslatedDescriptionChanged = translatedDescriptionChanged
            };
            await versions.AddAsync(version);
            
            logger.LogInformation("Updated artist commentary for post #{PostId}: {Commentary}", postId, commentary);
        }

        await context.SaveChangesAsync();

        return ServiceResult.Ok();
    }
}