namespace CRbooru.Models.FormModels;

public class PostFormModel
{
    public int UploadMediaAssetId { get; set; } // TODO move into newpostformmodel
    public int PostId { get; set; }
    public int UploadId { get; set; }
    public string? Source { get; set; }
    public PostRating Rating { get; set; }
    public int? Parent { get; set; }
    public required string TagString { get; set; }
}
