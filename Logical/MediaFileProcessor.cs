using System.Security.Cryptography;
using CRbooru.Models;
using Microsoft.Extensions.Logging.Abstractions;
using NetVips;

namespace CRbooru.Logical;

public static class MediaFileProcessor
{
    private static readonly string[] SupportedFileTypes = [
        "png", "jpg", "webp", "avif", "gif", "jpeg"
    ];

    public static string ComputeFileMd5(FileStream fileStream)
    {
        using var md5 = MD5.Create();
        fileStream.Position = 0;
        byte[] fileHashBytes = md5.ComputeHash(fileStream);
        return Convert.ToHexString(fileHashBytes).ToLowerInvariant();
    }

    public static MediaAsset ProcessFile(FileStream fileStream, string imagesRoot, ILogger? logger = null)
    {
        logger ??= NullLogger.Instance;

        logger.LogDebug("Processing file: {FileName} ({Length} bytes)", fileStream.Name, fileStream.Length);

        // Check if it's a supported file type
        string extension = Path.GetExtension(fileStream.Name).ToLowerInvariant()[1..];
        if (!SupportedFileTypes.Contains(extension)) {
            throw new InvalidOperationException("Unsupported file type");
        }

        fileStream.Position = 0;
        using var image = Image.NewFromStream(fileStream);
        var width = image.Width;
        var height = image.Height;

        // Get the file's md5 hash
        string md5Hash = ComputeFileMd5(fileStream);
        logger.LogDebug("Computed md5 hash: {Md5Hash}", md5Hash);

        // Get the image's pixel hash
        using var md5 = MD5.Create();
        byte[] pixelData = image.WriteToMemory<byte>();
        byte[] pixelHashBytes = md5.ComputeHash(pixelData);
        string pixelHash = Convert.ToHexString(pixelHashBytes).ToLowerInvariant();
        logger.LogDebug("Computed pixel hash: {PixelHash}", pixelHash);

        MediaAsset mediaAsset = new(md5Hash, pixelHash, extension, fileStream.Length, width, height);

        // Compute paths and create required dirs
        string originalPath = mediaAsset.GetFilePath(imagesRoot, MediaAssetVariantType.Original).Path;
        string samplePath = mediaAsset.GetFilePath(imagesRoot, MediaAssetVariantType.Sample).Path;
        string thumbnailPath = mediaAsset.GetFilePath(imagesRoot, MediaAssetVariantType.Thumbnail).Path;
        string originalDir = Path.GetDirectoryName(originalPath)!;
        string sampleDir = Path.GetDirectoryName(samplePath)!;
        string thumbnailDir = Path.GetDirectoryName(thumbnailPath)!;
        Directory.CreateDirectory(originalDir);
        
        // Save the original image
        image.WriteToFile(originalPath);
        logger.LogDebug("Saved original image to {OriginalPath}", originalPath);
        
        // Generate and save thumbnail and sample image if needed
        
        if (mediaAsset.HasThumbnail()) {
            using var thumbnail = image.ThumbnailImage(360, 360);
            Directory.CreateDirectory(thumbnailDir);
            thumbnail.WriteToFile(thumbnailPath);
            logger.LogDebug("Saved thumbnail image to {ThumbnailPath}", thumbnailPath);
        }

        if (mediaAsset.HasSample()) {
            using var sample = image.ThumbnailImage(850);
            Directory.CreateDirectory(sampleDir);
            sample.WriteToFile(samplePath);
            logger.LogDebug("Saved sample image to {SamplePath}", samplePath);
        }

        logger.LogDebug("File processing finished");

        return mediaAsset;
    }
}
