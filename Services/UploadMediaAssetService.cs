using Microsoft.EntityFrameworkCore;
using CRbooru.Data;
using CRbooru.Models;

namespace CRbooru.Services;

public class UploadMediaAssetService
{
    private readonly CRbooruContext _context;

    public UploadMediaAssetService(CRbooruContext context)
    {
        _context = context;
    }

    public IQueryable<UploadMediaAsset> Query()
    {
        return _context.UploadMediaAssets
            .Include(uma => uma.MediaAsset)
            .Include(uma => uma.Upload)
            .OrderByDescending(uma => uma.Id);
    }

    public async Task<UploadMediaAsset?> Get(int id)
    {
        return await Query().FirstOrDefaultAsync(uma => uma.Id == id);
    }
}