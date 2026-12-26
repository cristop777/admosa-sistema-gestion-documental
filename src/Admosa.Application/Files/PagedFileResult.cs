
namespace Admosa.Application.Files;

public class PagedFileResult
{
    public IReadOnlyList<FileListItem> Items { get; set; } =
        Array.Empty<FileListItem>();

    public int Page { get; set; }

    public int PageSize { get; set; }

    public int TotalItems { get; set; }

    public int TotalPages =>
        PageSize > 0
            ? (int)Math.Ceiling((double)TotalItems / PageSize)
            : 0;

    public bool HasPreviousPage => Page > 1;

    public bool HasNextPage => Page < TotalPages;
}
