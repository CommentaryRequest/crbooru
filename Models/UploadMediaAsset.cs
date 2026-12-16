namespace CRbooru.Models;

public class UploadMediaAsset
{
    public int Id { get; set; }
    
    public int UploadId { get; set; }
    public Upload Upload { get; set; } = null!;
    
    public int MediaAssetId { get; set; }
    public MediaAsset MediaAsset { get; set; } = null!;
    
    public string? Source { get; set; }
}