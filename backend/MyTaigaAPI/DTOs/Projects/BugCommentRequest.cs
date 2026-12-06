using System.ComponentModel.DataAnnotations;

namespace MyTaigaAPI.DTOs.Projects;

public class BugCommentRequest
{
    [Required, StringLength(5000)]
    public string Content { get; set; } = string.Empty;
}
