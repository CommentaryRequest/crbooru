using Microsoft.EntityFrameworkCore;
using CRbooru.Data;
using CRbooru.Models;

namespace CRbooru.Services;

public class UploadMediaAssetService(CRbooruContext context)
{
    public IQueryable<UploadMediaAsset> Query()
    {
        return context.UploadMediaAssets
            .Include(uma => uma.MediaAsset)
            .Include(uma => uma.Upload)
            .OrderByDescending(uma => uma.Id);
    }

    public async Task<UploadMediaAsset?> Get(int id)
    {
        return await Query().FirstOrDefaultAsync(uma => uma.Id == id);
    }
}