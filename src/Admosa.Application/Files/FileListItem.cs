
namespace Admosa.Application.Files;

public class FileListItem
{
    public Guid Id { get; set; }

    public string OriginalName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long SizeBytes { get; set; }

    public string OwnerName { get; set; } = string.Empty;

    public DateTime UploadedAt { get; set; }
}
