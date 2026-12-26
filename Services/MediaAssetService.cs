using Microsoft.EntityFrameworkCore;
using CRbooru.Data;
using CRbooru.Models;
using CRbooru.Logical;

namespace CRbooru.Services;

public class MediaAssetService(CRbooruContext context, StorageOptions storageOptions, ILogger<MediaAssetService> logger)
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

    public async Task<MediaAsset> CreateFromFile(IFormFile file)
    {
        var tempPath = Path.GetTempFileName() + Path.GetExtension(file.FileName);
        await using (var stream = new FileStream(tempPath, FileMode.Create)) {
            await file.CopyToAsync(stream);
        }
        
        logger.LogDebug("Processing file {FileName} ({Length} bytes, type: {ContentType})", file.FileName, file.Length, file.ContentType);
        
        try {
            await using var stream = File.OpenRead(tempPath);
            var md5 = MediaFileProcessor.ComputeFileMd5(stream);
            var assetByMd5 = await ByMd5(md5);
            if (assetByMd5 != null) {
                logger.LogDebug("Asset already exists: {MediaAsset}", assetByMd5);
                return assetByMd5;
            }

            var mediaAsset = MediaFileProcessor.ProcessFile(stream, storageOptions.ImagesPath, logger);
            context.MediaAssets.Add(mediaAsset);
            await context.SaveChangesAsync();
            logger.LogInformation("Created new media asset: {MediaAsset}", mediaAsset);

            return mediaAsset;
        } finally {
            File.Delete(tempPath);
        }
    }
}
