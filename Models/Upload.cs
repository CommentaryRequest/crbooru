namespace CRbooru.Models;

public enum UploadStatus : byte
{
    Pending,
    Success,
    Error
}

public class Upload
{
    public int Id { get; set; }
    public required User Uploader { get; set; }
    public UploadStatus Status { get; set; } = UploadStatus.Pending;
    public List<UploadMediaAsset> UploadMediaAssets { get; set; } = new();
    public string? StatusMessage { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public override string ToString() => $"Upload #{Id} (uploader: {Uploader}; {Status}; {UploadMediaAssets.Count} assets; message={StatusMessage})";
}
