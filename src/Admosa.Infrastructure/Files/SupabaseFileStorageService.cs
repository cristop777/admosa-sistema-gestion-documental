using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Admosa.Application.Files;
using Microsoft.Extensions.Configuration;

namespace Admosa.Infrastructure.Files;

public sealed class SupabaseFileStorageService : IFileStorageService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly string _supabaseUrl;
    private readonly string _secretKey;
    private readonly string _bucket;

    public SupabaseFileStorageService(
        IConfiguration configuration,
        IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;

        _supabaseUrl =
            configuration["Storage:SupabaseUrl"]?.TrimEnd('/')
            ?? throw new InvalidOperationException(
                "No se ha configurado Storage:SupabaseUrl.");

        _secretKey =
            configuration["Storage:SupabaseSecretKey"]
            ?? throw new InvalidOperationException(
                "No se ha configurado Storage:SupabaseSecretKey.");

        _bucket =
            configuration["Storage:SupabaseBucket"]
            ?? throw new InvalidOperationException(
                "No se ha configurado Storage:SupabaseBucket.");

        if (!Uri.TryCreate(_supabaseUrl, UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException(
                "La URL de Supabase debe ser HTTPS y válida.");
        }

        if (string.IsNullOrWhiteSpace(_secretKey)
            || string.IsNullOrWhiteSpace(_bucket))
        {
            throw new InvalidOperationException(
                "La configuración de Supabase está incompleta.");
        }
    }

    public async Task<string> SaveAsync(
        Stream fileStream,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        if (fileStream is null || !fileStream.CanRead)
        {
            throw new ArgumentException(
                "El flujo del archivo no es válido.",
                nameof(fileStream));
        }

        var storageKey = Guid.NewGuid().ToString("N");

        var url = BuildObjectUrl(storageKey);

        using var request = new HttpRequestMessage(HttpMethod.Post, url);

        AddApiKey(request);

        request.Headers.Add("x-upsert", "false");

        var contentType = GetContentType(fileName);

        request.Content = new StreamContent(fileStream);
        request.Content.Headers.ContentType =
            new MediaTypeHeaderValue(contentType);

        using var response = await _httpClientFactory
            .CreateClient()
            .SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);

        await EnsureSuccessAsync(response, cancellationToken);

        return storageKey;
    }

    public async Task<Stream?> GetAsync(
        string storageKey,
        CancellationToken cancellationToken = default)
    {
        ValidateStorageKey(storageKey);

        var url =
            $"{_supabaseUrl}/storage/v1/object/authenticated/" +
            $"{Uri.EscapeDataString(_bucket)}/" +
            $"{Uri.EscapeDataString(storageKey)}";

        using var request = new HttpRequestMessage(HttpMethod.Get, url);

        AddApiKey(request);

        using var response = await _httpClientFactory
            .CreateClient()
            .SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        await EnsureSuccessAsync(response, cancellationToken);

        var memoryStream = new MemoryStream();

        await using (var responseStream =
            await response.Content.ReadAsStreamAsync(cancellationToken))
        {
            await responseStream.CopyToAsync(
                memoryStream,
                cancellationToken);
        }

        memoryStream.Position = 0;

        return memoryStream;
    }

    public async Task DeleteAsync(
        string storageKey,
        CancellationToken cancellationToken = default)
    {
        ValidateStorageKey(storageKey);

        var url =
            $"{_supabaseUrl}/storage/v1/object/{Uri.EscapeDataString(_bucket)}";

        using var request = new HttpRequestMessage(HttpMethod.Delete, url);

        AddApiKey(request);

        var payload = JsonSerializer.Serialize(new
        {
            prefixes = new[] { storageKey }
        });

        request.Content = new StringContent(
            payload,
            Encoding.UTF8,
            "application/json");

        using var response = await _httpClientFactory
            .CreateClient()
            .SendAsync(request, cancellationToken);

        await EnsureSuccessAsync(response, cancellationToken);
    }

    private string BuildObjectUrl(string storageKey)
    {
        ValidateStorageKey(storageKey);

        return
            $"{_supabaseUrl}/storage/v1/object/" +
            $"{Uri.EscapeDataString(_bucket)}/" +
            $"{Uri.EscapeDataString(storageKey)}";
    }

    private void AddApiKey(HttpRequestMessage request)
    {
        request.Headers.Add("apikey", _secretKey);
    }

    private static string GetContentType(string fileName)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();

        return extension switch
        {
            ".pdf" => "application/pdf",

            ".docx" =>
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document",

            ".xlsx" =>
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",

            ".csv" => "text/csv",

            ".txt" => "text/plain",

            ".jpg" or ".jpeg" => "image/jpeg",

            ".png" => "image/png",

            _ => "application/octet-stream"
        };
    }

    private static void ValidateStorageKey(string storageKey)
    {
        if (!Guid.TryParseExact(storageKey, "N", out _))
        {
            throw new ArgumentException(
                "La clave de almacenamiento no es válida.",
                nameof(storageKey));
        }
    }

    private static async Task EnsureSuccessAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var statusCode = (int)response.StatusCode;

        var errorBody = await response.Content.ReadAsStringAsync(
            cancellationToken);

        var detail = string.IsNullOrWhiteSpace(errorBody)
            ? "Sin detalles adicionales."
            : errorBody.Length > 500
                ? errorBody[..500]
                : errorBody;

        throw new HttpRequestException(
            $"Supabase Storage respondió HTTP {statusCode}. {detail}",
            null,
            response.StatusCode);
    }
}
