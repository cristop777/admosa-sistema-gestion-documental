
using System.IO.Compression;
using System.Text;

namespace Admosa.Infrastructure.Files;

public static class FileContentValidator
{
    private static readonly byte[] PdfSignature =
        Encoding.ASCII.GetBytes("%PDF-");

    private static readonly byte[] PngSignature =
    [
        0x89, 0x50, 0x4E, 0x47,
        0x0D, 0x0A, 0x1A, 0x0A
    ];

    private static readonly byte[] JpegSignature =
    [
        0xFF, 0xD8, 0xFF
    ];

    public static bool IsValid(
        string extension,
        byte[] content)
    {
        if (content is null || content.Length == 0)
            return false;

        extension = extension.ToLowerInvariant();

        return extension switch
        {
            ".pdf" => HasSignature(content, PdfSignature),

            ".png" => HasSignature(content, PngSignature),

            ".jpg" or ".jpeg" =>
                HasSignature(content, JpegSignature),

            ".docx" => IsValidOfficeDocument(
                content,
                "word/document.xml"),

            ".xlsx" => IsValidOfficeDocument(
                content,
                "xl/workbook.xml"),

            ".txt" or ".csv" => IsValidUtf8Text(content),

            _ => false
        };
    }

    private static bool HasSignature(
        byte[] content,
        byte[] signature)
    {
        if (content.Length < signature.Length)
            return false;

        return content
            .Take(signature.Length)
            .SequenceEqual(signature);
    }

    private static bool IsValidOfficeDocument(
        byte[] content,
        string requiredEntry)
    {
        try
        {
            using var memoryStream =
                new MemoryStream(content);

            using var archive = new ZipArchive(
                memoryStream,
                ZipArchiveMode.Read,
                leaveOpen: false);

            var hasContentTypes = archive.Entries.Any(
                entry => entry.FullName ==
                    "[Content_Types].xml");

            var hasRequiredDocument = archive.Entries.Any(
                entry => entry.FullName == requiredEntry);

            return hasContentTypes && hasRequiredDocument;
        }
        catch (InvalidDataException)
        {
            return false;
        }
        catch (IOException)
        {
            return false;
        }
    }

    private static bool IsValidUtf8Text(byte[] content)
    {
        try
        {
            var encoding = new UTF8Encoding(
                encoderShouldEmitUTF8Identifier: false,
                throwOnInvalidBytes: true);

            _ = encoding.GetString(content);

            return true;
        }
        catch (DecoderFallbackException)
        {
            return false;
        }
    }
}
