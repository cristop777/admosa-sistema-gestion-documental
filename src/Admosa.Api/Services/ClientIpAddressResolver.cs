using System.Net;

namespace Admosa.Api.Services;

public static class ClientIpAddressResolver
{
    // IP informativa para auditoría.
    // X-Forwarded-For no se considera una fuente autenticada.
    public static string? GetAuditClientIp(HttpContext context)
    {
        var forwardedFor = context.Request.Headers[
            "X-Forwarded-For"].FirstOrDefault();

        if (!string.IsNullOrWhiteSpace(forwardedFor))
        {
            var firstAddress = forwardedFor
                .Split(',', StringSplitOptions.TrimEntries)
                .FirstOrDefault();

            if (!string.IsNullOrWhiteSpace(firstAddress) &&
                IPAddress.TryParse(firstAddress, out var parsedIp))
            {
                return parsedIp.ToString();
            }
        }

        return context.Connection.RemoteIpAddress?.ToString();
    }

    // IP del extremo que se conecta directamente a la aplicación.
    // No utiliza encabezados proporcionados por el cliente.
    public static string? GetRemoteIp(HttpContext context)
    {
        return context.Connection.RemoteIpAddress?.ToString();
    }
}
