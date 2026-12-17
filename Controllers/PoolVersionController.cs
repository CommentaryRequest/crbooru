using CRbooru.Logical;
using Microsoft.AspNetCore.Mvc;
using CRbooru.Services;
using CRbooru.Models;
using CRbooru.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace CRbooru.Controllers;

[Route("pool_versions")]
public class PoolVersionController : Controller
{
    private readonly PoolVersionService _service;
    private readonly PoolService _pools;
    private readonly UserService _users;

    public PoolVersionController(PoolVersionService service, PoolService pools, UserService users)
    {
        _service = service;
        _pools = pools;
        _users = users;
    }

    public async Task<IActionResult> Index(int? poolId, int? userId, int page = 1, int limit = PaginatedViewModel.DEFAULT_PAGE_LIMIT)
    {
        var response = await _service.Query(poolId, userId)
            .OrderByDescending(p => p.Id)
            .ToResponsePageAsync(page, limit);
        var pool = poolId == null ? null : await _pools.GetAsync((int)poolId);
        var user = userId == null ? null : await _users.Get((int)userId);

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
