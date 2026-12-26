
namespace Admosa.Application.Files;

public interface IFileService
{
    Task<Guid> UploadAsync(
        Guid userId,
        string originalName,
        string contentType,
        Stream fileStream,
        long sizeBytes,
        string sourceIp,
        CancellationToken cancellationToken = default);

    Task<StoredFileDownload?> DownloadAsync(
        Guid userId,
        Guid fileId,
        string sourceIp,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(
        Guid userId,
        Guid fileId,
        string sourceIp,
        CancellationToken cancellationToken = default);

    Task<PagedFileResult> GetPagedAsync(
        Guid userId,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}

public class StoredFileDownload
{
    public Guid Id { get; set; }

    public string OriginalName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long SizeBytes { get; set; }

    public Stream Content { get; set; } = Stream.Null;
}
