using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using CRbooru.Data;
using CRbooru.Models;

namespace CRbooru.Services;

public class UserService(CRbooruContext context)
{
    public ValueTask<User?> Get(int id)
    {
        return context.Users.FindAsync(id);
    }

    public async Task<User?> ByName(string name)
    {
        return await context.Users.FirstOrDefaultAsync(u => name == u.Name);
    }

    public IQueryable<User> Query()
    {
        return context.Users.OrderByDescending(u => u.Id);
    }

    public async Task<User?> GetCurrentUser(ClaimsPrincipal user)
    {
        if (user.Identity?.IsAuthenticated != true) {
            return null;
        }

        string? userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) {
            return null;
        }
        return await Get(int.Parse(userId));
    }

    public async Task<User> GetSystemUserAsync()
    {
        var user = await context.Users.SingleOrDefaultAsync(u => u.Role == UserRole.System);
        return user ?? throw new InvalidOperationException("System user does not exist, run dotnet ef database update.");
    }

    public bool Any()
    {
        return context.Users.Any();
    }

    public async Task Add(User user)
    {
        context.Users.Add(user);
        await context.SaveChangesAsync();
    }

    public async Task<List<User>> ListAsync()
    {
        return await context.Users.OrderByDescending(u => u.Id).ToListAsync();
    }
}
