using CRbooru.Logical;
using CRbooru.Models;
using CRbooru.Models.ViewModels;
using CRbooru.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CRbooru.Controllers;

[Route("artist_commentary_versions")]
public class ArtistCommentaryVersionController : Controller
{
    private ArtistCommentaryVersionService _service;
    private ArtistCommentaryService _commentaries;
    private UserService _users;

    public ArtistCommentaryVersionController(ArtistCommentaryVersionService service, ArtistCommentaryService commentaries, UserService users)
    {
        _service = service;
        _commentaries = commentaries;
        _users = users;
    }
    
    public async Task<IActionResult> Index(int? postId, int? updaterId, int page = 1, int limit = PaginatedViewModel.DEFAULT_PAGE_LIMIT)
    {
        int? commentaryId = null;
        if (postId != null) {
            var commentary = await _commentaries.ByPost((int)postId);
            if (commentary == null) {
                return NotFound();
            }

            commentaryId = commentary.Id;
        }

        var response = await _service.Query(commentaryId, updaterId)
            .Include(a => a.ArtistCommentary)
                .ThenInclude(a => a.Post)
                    .ThenInclude(p => p.MediaAsset)
            .ToResponsePageAsync(page, limit);
        var model = new ArtistCommentaryVersionListViewModel {
            ArtistCommentaryVersions = response.Items,
            PaginationInfo = response.PaginationInfo
        };

        if (postId != null) {
            model.RouteValues["postId"] = postId.ToString()!;
            model.PostId = postId;
        }
        if (updaterId != null) {
            model.RouteValues["updaterId"] = updaterId.ToString()!;
            model.Updater = await _users.Get((int)updaterId);
        }

        return View(model);
    }
}