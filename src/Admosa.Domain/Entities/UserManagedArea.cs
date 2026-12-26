namespace Admosa.Domain.Entities;

public class UserManagedArea
{
    public Guid UserId { get; set; }

    public Guid AreaId { get; set; }

    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
}