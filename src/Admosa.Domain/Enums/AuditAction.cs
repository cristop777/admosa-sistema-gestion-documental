namespace Admosa.Domain.Enums;

public enum AuditAction
{
    LoginSuccess = 1,
    LoginFailed = 2,
    Logout = 3,
    FileUploaded = 4,
    FileDownloaded = 5,
    FileDeleted = 6,
    AccessDenied = 7
}