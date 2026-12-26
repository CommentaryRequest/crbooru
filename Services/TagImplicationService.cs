using Microsoft.EntityFrameworkCore;
using CRbooru.Data;
using CRbooru.Models;
using SQLitePCL;

namespace CRbooru.Services;

public class TagImplicationService(CRbooruContext context, TagService tags)
{
    public IQueryable<TagImplication> Query()
    {
        return context.TagImplications
            .OrderByDescending(t => t.Id)
            .Include(t => t.Antecedent)
            .Include(t => t.Consequent);
    }

    public async Task<List<TagImplication>> ByAntecedent(int id)
    {
        return await Query().Where(t => t.AntecedentId == id).ToListAsync();
    }

    public async Task<List<TagImplication>> ByConsequent(int id)
    {
        return await Query().Where(t => t.ConsequentId == id).ToListAsync();
    }

    public async Task<TagImplication?> GetAsync(int id)
    {
        return await Query().FirstOrDefaultAsync(t => t.Id == id);
    }

    public async Task<bool> HasLoopedImplications(Tag antecedent, Tag consequent)
    {
        var visited = new HashSet<int>();
        var pending = new Stack<int>();
        pending.Push(consequent.Id);

        while (pending.TryPop(out var current)) {
            if (current == antecedent.Id) {
                return true;
            }

            if (!visited.Add(current)) {
                continue;
            }

            var implications = await Query()
                .Where(t => t.AntecedentId == current)
                .Select(t => t.ConsequentId)
                .ToListAsync();

            foreach (var c in implications) {
                pending.Push(c);
            }
        }

        return false;
    }

    public async Task<ServiceResult<TagImplication>> AddAsync(Tag antecedent, Tag consequent)
    {
        if (antecedent.Id == consequent.Id) {
            return ServiceResult<TagImplication>.Fail(ServiceStatus.Invalid, "Cannot imply a tag to itself");
        }

        if (antecedent.Category != consequent.Category) {
            return ServiceResult<TagImplication>.Fail(ServiceStatus.Invalid, "Cannot imply tags with different categories");
        }

        if (Query().Any(t => t.AntecedentId == antecedent.Id && t.ConsequentId == consequent.Id)) {
            return ServiceResult<TagImplication>.Fail(ServiceStatus.Duplicate, "Implication already exists");
        }

        if (await HasLoopedImplications(antecedent, consequent)) {
            return ServiceResult<TagImplication>.Fail(ServiceStatus.Invalid, "Implication would create a loop");
        }

        var implication = new TagImplication {
            AntecedentId = antecedent.Id,
            ConsequentId = consequent.Id
        };
        context.TagImplications.Add(implication);
        await context.SaveChangesAsync();

        return ServiceResult<TagImplication>.Ok(implication);
    }

    public async Task<ServiceResult<TagImplication>> AddAsync(string antecedentName, string consequentName)
    {
        var tags1 = await tags.ResolveTags([antecedentName, consequentName]);
        var antecedent = tags1.ElementAt(0);
        var consequent = tags1.ElementAt(1);
        return await AddAsync(antecedent, consequent);
    }

    public async Task RemoveAsync(TagImplication implication)
    {
        context.TagImplications.Remove(implication);
        await context.SaveChangesAsync();
    }
}
