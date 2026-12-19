using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace CRbooru.Models;

public enum MediaAssetVariantType
{
    Original,
    Sample,
    Thumbnail
}

public record MediaAssetVariantInfo(string Path, MediaAssetVariantType EffectiveVariantType);

[Index(nameof(Md5), IsUnique = true)]
public class MediaAsset
{
    public int Id { get; private set; }
    [MaxLength(32)]
    public string Md5 { get; private set; }
    public string PixelHash { get; private set; }
    public string FileType { get; private set; }
    public long FileSize { get; private set; }
    public int Width { get; private set; }
    public int Height { get; private set; }
    public Post? Post { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

    public MediaAsset(string md5, string pixelHash, string fileType, long fileSize, int width, int height)
    {
        Md5 = md5;
        PixelHash = pixelHash;
        FileType = fileType;
        FileSize = fileSize;
        Width = width;
        Height = height;
    }

    public bool HasThumbnail() => Width > 360 || Height > 360;
    public bool HasSample() => Width > 850 || Height > 850;

    public MediaAssetVariantInfo GetFilePath(string basePath, MediaAssetVariantType variant)
    {
        if (
            (variant == MediaAssetVariantType.Sample && !HasSample()) ||
            (variant == MediaAssetVariantType.Thumbnail && !HasThumbnail())
        ) {
            variant = MediaAssetVariantType.Original;
        }
        
        string variantDir = variant switch
        {
            MediaAssetVariantType.Original => "original",
            MediaAssetVariantType.Sample => "sample",
            MediaAssetVariantType.Thumbnail => "thumb",
            _ => throw new ArgumentOutOfRangeException(nameof(MediaAssetVariantType), variant, null)
        };
        string fileType = variant == MediaAssetVariantType.Original ? FileType : "jpg";
        string path = Path.Combine(basePath, variantDir, Md5[0..2], Md5[2..4], $"{Md5}.{fileType}");
        return new(path, variant);
    }
}
