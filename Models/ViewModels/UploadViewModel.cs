namespace CRbooru.Models.ViewModels;

public class UploadViewModel
{
    public Upload Upload { get; set; }
    public UploadMediaAsset? UploadMediaAsset { get; set; }

    public UploadViewModel(Upload upload, UploadMediaAsset? uploadMediaAsset)
    {
        Upload = upload;
        UploadMediaAsset = uploadMediaAsset;
    }
}
