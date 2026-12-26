
namespace Admosa.Domain.Entities;

public class StoredFile
{
    public Guid Id { get; set; } = Guid.NewGuid();

    // Puede quedar null si se elimina físicamente el usuario.
    public Guid? OwnerUserId { get; set; }

    // Área que tenía el archivo al momento de su carga.
    public Guid? AreaId { get; set; }

    // Información histórica del propietario.
    public string OwnerNameSnapshot { get; set; } = string.Empty;

    public string OriginalName { get; set; } = string.Empty;

    // Referencia interna al almacenamiento privado.
    public string StorageKey { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long SizeBytes { get; set; }

    public string ChecksumSha256 { get; set; } = string.Empty;

    // Borrado lógico.
    public bool IsDeleted { get; set; }

    public Guid? DeletedByUserId { get; set; }

    public string? DeletedByNameSnapshot { get; set; }

    public DateTime? DeletedAt { get; set; }

    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
}
