using CRbooru.Extensions;
using Microsoft.AspNetCore.Mvc;
using CRbooru.Services;
using CRbooru.Logical;
using CRbooru.Models.FormModels;
using CRbooru.Models.ViewModels;

namespace CRbooru.Controllers;

[Route("posts")]
public class PostController(
    PostService service,
    UserService users,
    PoolPostService poolPosts,
    ArtistCommentaryService commentaries,
    PostCreateService postCreate)
    : Controller
{
    public async Task<IActionResult> Index(string tags = "", int page = 1, int limit = PaginatedViewModel.DEFAULT_PAGE_LIMIT)
    {
        page = Math.Max(1, page);
        List<SearchTerm> parsedQuery;
        try {
            parsedQuery = QueryParser.ParseQuery(tags);
        } catch (QueryParserException exc) {
            ViewData["SearchError"] = exc.Message;
            return View("SearchError");
        }
        
        var (postQuery, queryLimit) = service.QuerySearch(parsedQuery);
        if (queryLimit != PaginatedViewModel.DEFAULT_PAGE_LIMIT && limit == PaginatedViewModel.DEFAULT_PAGE_LIMIT) {
            limit = queryLimit;
        }

        var response = await postQuery.ToResponsePageAsync(page, limit);

        var relatedTags = response.Items
            .SelectMany(p => p.Tags)
            .GroupBy(t => t.Id)
            .Select(g => new { Tag = g.First(), Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .Take(20)
            .Select(x => x.Tag);

        var model = new PostListViewModel {
            Posts = response.Items,
            SearchQuery = tags,
            RelatedTags = relatedTags,
            PaginationInfo = response.PaginationInfo,
            RouteValues = new() {
                ["tags"] = tags
            }
        };

        return View(model);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Show(int id, string tags = "")
    {
        var post = await service.GetFamily(id);
        if (post == null) {
            return NotFound();
        }

        var pools = await poolPosts.GetPostPools(id);
        var commentary = await commentaries.ByPost(id);

        PostViewModel model = new(post, pools, commentary, tags);

        return View(model);
    }

    [HttpPost("new")]
    public async Task<IActionResult> Create(NewPostFormModel model)
    {
        var currentUser = await users.GetCurrentUser(this.User);
        if (currentUser == null) {
            return RedirectToAction("Login", "User");
        }

        var result = await postCreate.CreateAsync(currentUser, model);
        this.SetResultMessage(result);

        if (result.Status == ServiceStatus.Forbid) {
            return Forbid();
        }
        
        if (result.Status == ServiceStatus.Duplicate) {
            return RedirectToAction("Show", new { id = result.Value!.Id });
        }
        
        if (!result.Success) {
            return RedirectToAction("Show", "Upload", new { id = model.UploadId });
        }
            
        return RedirectToAction("Show", new { id = result.Value!.Id });
    }

    [HttpPost("edit")]
    public async Task<IActionResult> Edit(PostFormModel model)
    {
        var currentUser = await users.GetCurrentUser(this.User);
        if (currentUser == null) {
            return RedirectToAction("Login", "User");
        }

        var post = await service.Get(model.PostId);
        if (post == null) {
            return NotFound();
        }

        var result = await service.EditAsync(currentUser, post, model);
        this.SetResultMessage(result);
        return RedirectToAction("Show", new { id = post.Id });
    }
}
