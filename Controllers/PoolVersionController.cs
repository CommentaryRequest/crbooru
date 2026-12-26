using CRbooru.Extensions;
using CRbooru.Logical;
using Microsoft.AspNetCore.Mvc;
using CRbooru.Services;
using CRbooru.Models.ViewModels;

namespace CRbooru.Controllers;

[Route("pool_versions")]
public class PoolVersionController(PoolVersionService service, PoolService pools, UserService users)
    : Controller
{
    public async Task<IActionResult> Index(int? poolId, int? userId, int page = 1, int limit = PaginatedViewModel.DEFAULT_PAGE_LIMIT)
    {
        var response = await service.Query(poolId, userId)
            .OrderByDescending(p => p.Id)
            .ToResponsePageAsync(page, limit);
        var pool = poolId == null ? null : await pools.GetAsync((int)poolId);
        var user = userId == null ? null : await users.Get((int)userId);

        var viewModel = new PoolVersionListViewModel {
            Versions = response.Items,
            Pool = pool,
            User = user,
            PaginationInfo = response.PaginationInfo,
        };
        
        viewModel.SetOptionalRouteValue("poolid", poolId);
        viewModel.SetOptionalRouteValue("userid", userId);
        
        return View(viewModel);
    }
}
