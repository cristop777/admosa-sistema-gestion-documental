
namespace Admosa.Application.Files;

public interface IFileAccessService
{
    Task<bool> CanAccessFileAsync(
        Guid userId,
        Guid fileId,
        CancellationToken cancellationToken = default);

    Task<bool> CanDeleteFileAsync(
        Guid userId,
        Guid fileId,
        CancellationToken cancellationToken = default);
}
