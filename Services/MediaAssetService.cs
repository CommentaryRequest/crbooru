using Microsoft.EntityFrameworkCore;
using CRbooru.Data;
using CRbooru.Models;
using CRbooru.Logical;

namespace CRbooru.Services;

public class MediaAssetService(CRbooruContext context, StorageOptions storageOptions)
{
    public ValueTask<MediaAsset?> Get(int id)
    {
        return context.MediaAssets.FindAsync(id);
    }

    public Task<MediaAsset?> ByMd5(string md5)
    {
        return context.MediaAssets.FirstOrDefaultAsync(m => md5 == m.Md5);
    }

    public IQueryable<MediaAsset> Query()
    {
        return context.MediaAssets
            .OrderByDescending(p => p.Id);
    }

    public async Task AddAsync(MediaAsset asset)
    {
        context.MediaAssets.Add(asset);
        await context.SaveChangesAsync();
    }

    public async Task<MediaAsset> CreateFromFile(IFormFile file)
    {
        var tempPath = Path.GetTempFileName() + Path.GetExtension(file.FileName);
        await using (var stream = new FileStream(tempPath, FileMode.Create)) {
            await file.CopyToAsync(stream);
        }

        try {
            await using var stream = File.OpenRead(tempPath);
            var md5 = MediaFileProcessor.ComputeFileMd5(stream);
            var assetByMd5 = await ByMd5(md5);
            if (assetByMd5 != null) {
                return assetByMd5;
            }

            var mediaAsset = MediaFileProcessor.ProcessFile(stream, storageOptions.ImagesPath);
            context.MediaAssets.Add(mediaAsset);
            await context.SaveChangesAsync();
            return mediaAsset;
        } finally {
            File.Delete(tempPath);
        }
    }
}
