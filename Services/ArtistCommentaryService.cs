using CRbooru.Data;
using CRbooru.Models;
using Microsoft.EntityFrameworkCore;

namespace CRbooru.Services;

public class ArtistCommentaryException : Exception
{
    public ArtistCommentaryException(string message) : base(message)
    {
    }
}

public class ArtistCommentaryService
{
    private CRbooruContext _context;
    private PostService _posts;
    private ArtistCommentaryVersionService _versions;

    public ArtistCommentaryService(CRbooruContext context, PostService posts, ArtistCommentaryVersionService versions)
    {
        _context = context;
        _posts = posts;
        _versions = versions;
    }

    public IQueryable<ArtistCommentary> Query()
    {
        return _context.ArtistCommentaries
            .OrderByDescending(c => c.Id);
    }

    public async Task<ArtistCommentary?> ByPost(int postId)
    {
        return await Query().FirstOrDefaultAsync(c => c.PostId == postId);
    }
    
    public async Task CreateOrUpdateAsync(User user, int postId, string? originalTitle, string? originalDescription, string? translatedTitle, string? translatedDescription)
    {
        var commentary = await ByPost(postId);
        if (commentary == null) {
            var post = await _posts.Get(postId);
            if (post == null) {
                throw new ArtistCommentaryException($"Post #{postId} does not exist");
            }

            commentary = new ArtistCommentary {
                PostId = postId,
                Post = post,
                OriginalTitle = originalTitle,
                OriginalDescription = originalDescription,
                TranslatedTitle = translatedTitle,
                TranslatedDescription = translatedDescription
            };
            _context.ArtistCommentaries.Add(commentary);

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
            await _versions.AddAsync(version, true);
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
            await _versions.AddAsync(version);
        }

        await _context.SaveChangesAsync();
    }
}