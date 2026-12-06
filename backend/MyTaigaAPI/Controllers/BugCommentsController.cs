using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyTaigaAPI.Data;
using MyTaigaAPI.DTOs.Projects;
using MyTaigaAPI.Entities;

namespace MyTaigaAPI.Controllers;

[ApiController]
[Authorize]
public class BugCommentsController(ScrumbanDbContext db) : ControllerBase
{
    private long UserId => long.Parse(User.FindFirst("sub")!.Value);
    private ObjectResult Reply(int code, string message, object? data = null) => StatusCode(code, new { success = code < 400, message, data });

    private async Task<int> Access(long projectId, bool write, CancellationToken ct)
    {
        var project = write
            ? await db.Projects.FromSqlInterpolated($"SELECT * FROM dbo.Project WITH(UPDLOCK,HOLDLOCK) WHERE ProjectId={projectId}").SingleOrDefaultAsync(ct)
            : await db.Projects.AsNoTracking().SingleOrDefaultAsync(p => p.ProjectId == projectId, ct);
        if (project is null || project.Status == "DELETED") return 404;
        if (!await db.ProjectMembers.AnyAsync(m => m.ProjectId == projectId && m.UserId == UserId, ct)) return 403;
        return write && project.Status != "ACTIVE" ? 409 : 200;
    }

    private ObjectResult Denied(int code) => Reply(code, code switch
    {
        403 => "Bạn không thuộc dự án này.",
        404 => "Không tìm thấy BUG.",
        _ => "Dự án đã đóng."
    });

    private static string AvatarCode(string name)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return parts.Length == 0 ? "?" : string.Concat(parts.Take(2).Select(part => char.ToUpperInvariant(part[0])));
    }

    private object Details(BugComment comment) => new
    {
        comment.BugCommentId,
        comment.BugId,
        comment.UserId,
        authorName = comment.User.FullName,
        authorAvatarCode = AvatarCode(comment.User.FullName),
        authorRole = "Thành viên",
        isEditable = comment.UserId == UserId,
        comment.Content,
        createdAt = DateTime.SpecifyKind(comment.CreatedAt, DateTimeKind.Utc),
        updatedAt = comment.UpdatedAt.HasValue ? DateTime.SpecifyKind(comment.UpdatedAt.Value, DateTimeKind.Utc) : (DateTime?)null
    };

    [HttpGet("api/v1/bugs/{bugId:long}/comments")]
    public async Task<IActionResult> List(long bugId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        if (bugId <= 0 || page <= 0 || pageSize is < 1 or > 100) return Reply(400, "Tham số phân trang hoặc mã BUG không hợp lệ.");
        var projectId = await db.Bugs.Where(b => b.BugId == bugId).Select(b => (long?)b.ProjectId).SingleOrDefaultAsync(ct);
        if (!projectId.HasValue) return Reply(404, "Không tìm thấy BUG.");
        var access = await Access(projectId.Value, false, ct);
        if (access != 200) return Denied(access);

        var query = db.BugComments.AsNoTracking().Where(c => c.BugId == bugId);
        var total = await query.LongCountAsync(ct);
        var skip = ((long)page - 1) * pageSize;
        if (skip > int.MaxValue) return Reply(400, "Trang vượt phạm vi hỗ trợ.");
        var rows = await query.Include(c => c.User).OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.BugCommentId)
            .Skip((int)skip).Take(pageSize).ToListAsync(ct);
        return Reply(200, "Lấy bình luận BUG thành công.", new { items = rows.Select(Details), total, page, pageSize });
    }

    [HttpPost("api/v1/bugs/{bugId:long}/comments")]
    public async Task<IActionResult> Create(long bugId, BugCommentRequest request, CancellationToken ct)
    {
        var content = request.Content.Trim();
        if (bugId <= 0) return Reply(400, "Mã BUG không hợp lệ.");
        if (string.IsNullOrWhiteSpace(content)) return Reply(400, "Nội dung bình luận không được để trống.");
        if (content.Length > 5000) return Reply(400, "Bình luận không được vượt quá 5000 ký tự.");

        var projectId = await db.Bugs.Where(b => b.BugId == bugId).Select(b => (long?)b.ProjectId).SingleOrDefaultAsync(ct);
        if (!projectId.HasValue) return Reply(404, "Không tìm thấy BUG.");
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var access = await Access(projectId.Value, true, ct);
        if (access != 200) return Denied(access);

        var comment = new BugComment { BugId = bugId, UserId = UserId, Content = content, CreatedAt = DateTime.UtcNow };
        db.BugComments.Add(comment);
        await db.SaveChangesAsync(ct);
        db.ActivityLogs.Add(new ActivityLog
        {
            ProjectId = projectId.Value,
            UserId = UserId,
            EntityType = "BUG_COMMENT",
            EntityId = comment.BugCommentId,
            Action = "BUG_COMMENT_CREATED",
            Description = "Thêm bình luận cho BUG.",
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        await db.Entry(comment).Reference(c => c.User).LoadAsync(ct);
        return Reply(201, "Đã thêm bình luận cho BUG.", Details(comment));
    }
}
