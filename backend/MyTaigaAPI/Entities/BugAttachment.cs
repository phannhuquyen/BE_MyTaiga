namespace MyTaigaAPI.Entities;

public class BugAttachment
{
    public long BugAttachmentId { get; set; }
    public long BugId { get; set; }
    public string FileName { get; set; } = null!;
    public string FilePath { get; set; } = null!;
    public long FileSize { get; set; }
    public long UploadedBy { get; set; }
    public DateTime UploadedAt { get; set; }
    public virtual Bug Bug { get; set; } = null!;
    public virtual User UploadedByNavigation { get; set; } = null!;
}
