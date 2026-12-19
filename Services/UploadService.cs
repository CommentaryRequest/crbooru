using Microsoft.EntityFrameworkCore;
using CRbooru.Data;
using CRbooru.Models;

namespace CRbooru.Services;

public class UploadService
{
    private readonly CRbooruContext _context;
    private readonly MediaAssetService _assets;

    public UploadService(CRbooruContext context, MediaAssetService assets)
    {
        _context = context;
        _assets = assets;
    }

    public IQueryable<Upload> Query()
    {
        return _context.Uploads
            .Include(u => u.UploadMediaAssets)
                .ThenInclude(u => u.MediaAsset)
                    .ThenInclude(m => m.Post)
            .Include(u => u.Uploader)
            .OrderByDescending(u => u.Id);
    }

    public Task<Upload?> Get(int id)
    {
        return _context.Uploads
            .Include(u => u.UploadMediaAssets)
                .ThenInclude(u => u.MediaAsset)
                    .ThenInclude(m => m.Post)
            .FirstOrDefaultAsync(u => u.Id == id);
    }

    public async Task<Upload> CreateAsync(User uploader, IEnumerable<IFormFile> files)
    {
        var upload = new Upload {
            Uploader = uploader,
            Status = UploadStatus.Pending,
            UploadMediaAssets = new()
        };

        _context.Uploads.Add(upload);
        await _context.SaveChangesAsync();

        try {
            foreach (var file in files) {
                var mediaAsset = await _assets.CreateFromFile(file);
                upload.UploadMediaAssets.Add(new UploadMediaAsset {
                    UploadId = upload.Id,
                    MediaAssetId = mediaAsset.Id,
                    Source = $"file://{file.FileName}"
                });
            }
            upload.Status = UploadStatus.Success;
        } catch (Exception exc) {
            upload.Status = UploadStatus.Error;
            upload.StatusMessage = exc.Message;
        }

        await _context.SaveChangesAsync();
        return upload;
    }
}
