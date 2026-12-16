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
    
    public async Task<IActionResult> Index(int? postId, int? updaterId, int page = 1, int limit = IPaginatedViewModel.DEFAULT_PAGE_LIMIT)
    {
        int? commentaryId = null;
        if (postId != null) {
            var commentary = await _commentaries.ByPost((int)postId);
            if (commentary == null) {
                return NotFound();
            }

            commentaryId = commentary.Id;
        }

        var query = _service.Query(commentaryId, updaterId);
        var totalCount = await query.CountAsync();
        var pagination = new PaginationInfo(page, totalCount, limit);
        var commentaryVersions = await query
            .AsSplitQuery()
            .Include(c => c.ArtistCommentary.Post)
                .ThenInclude(p => p.MediaAsset)
            .PaginateAsync(pagination);
        var model = new ArtistCommentaryVersionListViewModel {
            ArtistCommentaryVersions = commentaryVersions,
            PaginationInfo = pagination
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