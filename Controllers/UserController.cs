using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication;
using CRbooru.Services;
using CRbooru.Models;
using CRbooru.Logical;
using CRbooru.Models.FormModels;
using CRbooru.Models.ViewModels;

namespace CRbooru.Controllers;

[Route("users")]
public class UserController : Controller
{
    private readonly UserService _service;
    private readonly PostService _posts;
    private readonly PostVersionService _postVersions;
    private readonly PoolVersionService _poolVersions;
    private readonly ArtistCommentaryVersionService _artistCommentaryVersions;
    private readonly IPasswordHasher<User> _passwordHasher;

    public UserController(UserService service, PostService posts, PostVersionService postVersions, PoolVersionService poolVersions, ArtistCommentaryVersionService artistCommentaryVersions, IPasswordHasher<User> passwordHasher)
    {
        _service = service;
        _posts = posts;
        _postVersions = postVersions;
        _poolVersions = poolVersions;
        _artistCommentaryVersions = artistCommentaryVersions;
        _passwordHasher = passwordHasher;
    }

    public async Task<IActionResult> Index(int page = 1, int limit = IPaginatedViewModel.DEFAULT_PAGE_LIMIT)
    {
        var query = _service.Query();
        var totalCount = query.Count();
        var pagination = new PaginationInfo(page, totalCount, limit);
        var users = await query.PaginateAsync(pagination);
        var model = new UserListViewModel {
            Users = users,
            PaginationInfo = pagination
        };
        return View(model);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Show(int id)
    {
        var user = await _service.Get(id);
        if (user == null) {
            return NotFound();
        }

        var model = new UserViewModel {
            User = user,
            PostCount = _posts.ByUser(id).Count(),
            PostChangeCount = _postVersions.Query(null, id).Count(),
            PoolChangeCount = _poolVersions.Query(null, id).Count(),
            CommentaryChangeCount = _artistCommentaryVersions.Query(null, id).Count(),
            RecentPosts = _posts.ByUser(id).OrderByDescending(p => p.Id).Take(6).ToList()
        };

        // Specifying view name explicitly for Profile endpoint
        return View("Show", model);
    }

    [HttpGet("profile")]
    public async Task<IActionResult> Profile()
    {
        if (User.Identity?.IsAuthenticated == true) {
            string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId != null) {
                return await Show(int.Parse(userId));
            }
        }
        return RedirectToAction("ShowLogin");
    }

    [HttpGet("login")]
    public IActionResult ShowLogin()
    {
        if (User.Identity?.IsAuthenticated == true) {
            return RedirectToAction("Index", "Post");
        }

        return View("Login");
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginFormModel formModel)
    {
        if (User.Identity?.IsAuthenticated == true) {
            return RedirectToAction("Index", "Post");
        }

        formModel.Username = formModel.Username.Trim();

        // Does the user exist?
        var user = await _service.ByName(formModel.Username);
        if (user == null) {
            Response.StatusCode = 400;
            TempData["Error"] = "User does not exist";
            return View();
        }

        // Does the user have a password?
        if (user.PasswordHash == null) {
            Response.StatusCode = 400;
            TempData["Error"] = "User does not have a password";
            return View();
        }

        // Is the password correct?
        var result = _passwordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            formModel.Password);
        if (result == PasswordVerificationResult.Failed) {
            Response.StatusCode = 401;
            TempData["Error"] = "Incorrect password";
            return View();
        }

        // Create an authenticated identity
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Name)
        };

        var identity = new ClaimsIdentity(claims, "CRbooruSession");
        var principal = new ClaimsPrincipal(identity);
        await HttpContext.SignInAsync("CRbooruSession", principal);

        TempData["Information"] = $"You have been logged in as {user.Name}";
        return RedirectToAction("Index", "Post");
    }

    [HttpGet("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync("CRbooruSession");
        TempData["Information"] = "You have been logged out";
        return RedirectToAction("Index", "Post");
    }

    [HttpGet("signup")]
    public IActionResult ShowSignup()
    {
        if (User.Identity?.IsAuthenticated == true) {
            return RedirectToAction("Index", "Post");
        }

        return View("Signup");
    }

    [HttpPost("signup")]
    public async Task<IActionResult> Signup(SignupFormModel formModel)
    {
        formModel.Username = formModel.Username.Trim();
        
        // Is the username taken?
        if (await _service.ByName(formModel.Username) != null) {
            Response.StatusCode = 400;
            TempData["Error"] = "Name is already taken";
            return View();
        }

        // Is the username valid?
        string? validationResult = UserNameValidator.Validate(formModel.Username);
        if (validationResult != null) {
            Response.StatusCode = 400;
            TempData["Error"] = validationResult;
            return View();
        }

        // Password confirmation check
        if (formModel.Password != formModel.PasswordConfirmation) {
            Response.StatusCode = 400;
            TempData["Error"] = "Passwords do not match";
            return View();
        }

        // Create a new user
        var user = new User() {
            Name = formModel.Username,
            Role = _service.Any() ? UserRole.Member : UserRole.Admin
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, formModel.Password);
        await _service.Add(user);

        // Log the user in
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Name)
        };

        var identity = new ClaimsIdentity(claims, "CRbooruSession");
        var principal = new ClaimsPrincipal(identity);
        await HttpContext.SignInAsync("CRbooruSession", principal);

        TempData["Information"] = $"You have signed up as {user.Name}";
        return RedirectToAction("Show", new { id = user.Id });
    }
}
