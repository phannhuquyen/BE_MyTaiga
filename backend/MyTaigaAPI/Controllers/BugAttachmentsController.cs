using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyTaigaAPI.Data;
using MyTaigaAPI.Entities;
using MyTaigaAPI.Services;

namespace MyTaigaAPI.Controllers;

[ApiController]
[Authorize]
public class BugAttachmentsController(
    ScrumbanDbContext db, TaskFileStore store, CloudinaryImages cloud,
    SystemConfigService config, ILogger<BugAttachmentsController> logger) : ControllerBase
{
    private long UserId => long.Parse(User.FindFirst("sub")!.Value);
    private ObjectResult Reply(int code, string message, object? data = null) => StatusCode(code, new { success = code < 400, message, data });
    private object Details(BugAttachment file) => new
    {
        file.BugAttachmentId, file.BugId, file.FileName, file.FileSize, file.UploadedBy,
        uploadedAt = DateTime.SpecifyKind(file.UploadedAt, DateTimeKind.Utc),
        url = cloud.IsCloud(file.FilePath) ? cloud.Delivery(file.FilePath) : null,
        previewUrl = $"/api/v1/bug-attachments/{file.BugAttachmentId}/preview",
        downloadUrl = $"/api/v1/bug-attachments/{file.BugAttachmentId}/download"
    };
    private async Task<int> Access(long projectId, bool write, CancellationToken ct)
    {
        var project = write
            ? await db.Projects.FromSqlInterpolated($"SELECT * FROM dbo.Project WITH(UPDLOCK,HOLDLOCK) WHERE ProjectId={projectId}").SingleOrDefaultAsync(ct)
            : await db.Projects.AsNoTracking().SingleOrDefaultAsync(p => p.ProjectId == projectId, ct);
        if (project is null || project.Status == "DELETED") return 404;
        if (!await db.ProjectMembers.AnyAsync(m => m.ProjectId == projectId && m.UserId == UserId, ct)) return 403;
        return write && project.Status != "ACTIVE" ? 409 : 200;
    }
    private ObjectResult Denied(int code) => Reply(code, code switch { 403 => "Bạn không thuộc dự án này.", 404 => "Không tìm thấy Bug.", _ => "Dự án đã đóng." });

    [HttpPost("api/v1/bugs/{bugId:long}/attachments")]
    [RequestSizeLimit(272629760)]
    [RequestFormLimits(MultipartBodyLengthLimit = 272629760)]
    public async Task<IActionResult> Upload(long bugId, [FromForm] List<IFormFile> files, CancellationToken ct)
    {
        if (bugId <= 0) return Reply(400, "Mã Bug không hợp lệ.");
        if (files.Count is < 1 or > 10) return Reply(400, "Mỗi lần tải lên cần 1–10 tệp.");
        var maximum = Math.Min(25, await config.GetPositiveIntAsync("MAX_FILE_SIZE_MB", ct)) * 1048576L;
        var configured = await db.SystemConfigs.Where(c => c.ConfigKey == "ALLOWED_FILE_EXTENSIONS").Select(c => c.ConfigValue).SingleOrDefaultAsync(ct);
        var allowed = (configured ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var projectId = await db.Bugs.Where(b => b.BugId == bugId).Select(b => (long?)b.ProjectId).SingleOrDefaultAsync(ct);
        if (!projectId.HasValue) return Reply(404, "Không tìm thấy Bug.");
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var access = await Access(projectId.Value, true, ct); if (access != 200) return Denied(access);
        var cloudUrls = new List<string>(); var tempImages = new List<string>(); var paths = new List<string>(); var rows = new List<BugAttachment>(); var committed = false;
        try
        {
            Directory.CreateDirectory(store.Root);
            foreach (var file in files)
            {
                var name = TaskFileStore.FileName(file.FileName); var extension = Path.GetExtension(name).ToLowerInvariant();
                if (!allowed.Contains(extension) || !TaskFileStore.MimeTypes.ContainsKey(extension)) return Reply(400, "Định dạng tệp không được cho phép.");
                if (file.Length <= 0 || file.Length > maximum) return Reply(400, $"Tệp cần có dữ liệu và không vượt {maximum / 1048576} MB.");
                var key = Guid.NewGuid().ToString("N") + extension; var path = store.Resolve(key); paths.Add(path);
                await using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None)) await file.CopyToAsync(output, ct);
                if (new FileInfo(path).Length > maximum) return Reply(400, "Tệp vượt dung lượng cho phép.");
                TaskFileStore.Validate(path, extension);
                var stored = key;
                if (extension is ".png" or ".jpg" or ".jpeg")
                {
                    await using var input = System.IO.File.OpenRead(path);
                    stored = await cloud.UploadAsync(input, name, true, ct); cloudUrls.Add(stored); tempImages.Add(path);
                }
                rows.Add(new BugAttachment { BugId = bugId, FileName = name, FilePath = stored, FileSize = file.Length, UploadedBy = UserId, UploadedAt = DateTime.UtcNow });
            }
            db.BugAttachments.AddRange(rows); await db.SaveChangesAsync(ct);
            foreach (var row in rows) Log(projectId.Value, row.BugAttachmentId, "BUG_ATTACHMENT_UPLOADED");
            await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); committed = true;
            return Reply(201, "Tải tệp BUG thành công.", new { items = rows.Select(Details) });
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidDataException or DecoderFallbackException)
        { return Reply(400, "Tệp không hợp lệ: " + ex.Message); }
        finally
        {
            foreach (var path in tempImages) TryDelete(path);
            if (!committed)
            {
                foreach (var path in paths) TryDelete(path);
                foreach (var url in cloudUrls) await cloud.DeleteAsync(url);
            }
        }
    }

    [HttpDelete("api/v1/bug-attachments/{attachmentId:long}")]
    public async Task<IActionResult> Delete(long attachmentId, CancellationToken ct)
    {
        if (attachmentId <= 0) return Reply(400, "Mã tệp không hợp lệ.");
        var projectId = await db.BugAttachments.Where(a => a.BugAttachmentId == attachmentId).Select(a => (long?)a.Bug.ProjectId).SingleOrDefaultAsync(ct);
        if (!projectId.HasValue) return Reply(404, "Không tìm thấy tệp.");
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var access = await Access(projectId.Value, true, ct); if (access != 200) return Denied(access);
        var file = await db.BugAttachments.SingleOrDefaultAsync(a => a.BugAttachmentId == attachmentId, ct);
        if (file is null) return Reply(404, "Không tìm thấy tệp.");
        if (file.UploadedBy != UserId && !await db.ProjectMembers.AnyAsync(m => m.ProjectId == projectId && m.UserId == UserId && m.Role.RoleName == "MANAGER", ct))
            return Reply(403, "Chỉ người tải lên hoặc Manager được xóa tệp.");
        db.BugAttachments.Remove(file); Log(projectId.Value, attachmentId, "BUG_ATTACHMENT_DELETED");
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        if (cloud.IsCloud(file.FilePath)) await cloud.DeleteAsync(file.FilePath);
        else try { TryDelete(store.Resolve(file.FilePath)); } catch (ArgumentException) { }
        return Reply(200, "Xóa tệp BUG thành công.");
    }

    [HttpGet("api/v1/bug-attachments/{attachmentId:long}/download")]
    [HttpGet("api/v1/bug-attachments/{attachmentId:long}/preview")]
    public async Task<IActionResult> Read(long attachmentId, CancellationToken ct)
    {
        if (attachmentId <= 0) return Reply(400, "Mã tệp không hợp lệ.");
        var file = await db.BugAttachments.AsNoTracking().Include(a => a.Bug).SingleOrDefaultAsync(a => a.BugAttachmentId == attachmentId, ct);
        if (file is null) return Reply(404, "Không tìm thấy tệp.");
        var access = await Access(file.Bug.ProjectId, false, ct); if (access != 200) return Denied(access);
        var download = Request.Path.Value?.EndsWith("/download", StringComparison.OrdinalIgnoreCase) == true;
        if (cloud.IsCloud(file.FilePath)) { Response.Headers.CacheControl = "private, no-store"; return Redirect(cloud.Delivery(file.FilePath, download)); }
        string path; try { path = store.Resolve(file.FilePath); } catch (ArgumentException) { return Reply(404, "Tệp lưu trữ không khả dụng."); }
        if (!System.IO.File.Exists(path)) return Reply(404, "Tệp lưu trữ không khả dụng.");
        var extension = Path.GetExtension(path); var mime = TaskFileStore.MimeTypes[extension];
        if (!download && extension is not (".png" or ".jpg" or ".jpeg" or ".pdf" or ".txt")) return Reply(415, "Định dạng này chỉ hỗ trợ tải xuống.");
        Response.Headers.CacheControl = "private, no-store"; Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers.ContentSecurityPolicy = "sandbox; default-src 'none'";
        return download ? PhysicalFile(path, mime, TaskFileStore.FileName(file.FileName), enableRangeProcessing: true) : PhysicalFile(path, mime, enableRangeProcessing: true);
    }

    private void Log(long projectId, long id, string action) => db.ActivityLogs.Add(new ActivityLog
    { ProjectId = projectId, UserId = UserId, EntityType = "BUG_ATTACHMENT", EntityId = id, Action = action, Description = action, CreatedAt = DateTime.UtcNow });
    private void TryDelete(string path)
    { try { System.IO.File.Delete(path); } catch (IOException) { logger.LogWarning("Could not remove an unreferenced bug file."); } catch (UnauthorizedAccessException) { logger.LogWarning("Bug file cleanup denied."); } }
}
