namespace MyTaigaAPI.Entities;

public class BugComment
{
    public long BugCommentId { get; set; }
    public long BugId { get; set; }
    public long UserId { get; set; }
    public string Content { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public virtual Bug Bug { get; set; } = null!;
    public virtual User User { get; set; } = null!;
}
