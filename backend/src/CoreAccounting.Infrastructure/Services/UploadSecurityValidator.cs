using System.IO.Compression;

namespace CoreAccounting.Infrastructure.Services;

public static class UploadSecurityValidator
{
    public const long MaxUploadBytes = 5L * 1024 * 1024; // 5 MB
    private const int MaxZipEntries = 200;
    private const long MaxZipUncompressedBytes = 25L * 1024 * 1024; // 25 MB
    private const double MaxCompressionRatio = 50.0;

    public static string NormalizeTemplateLang(string? lang) =>
        string.Equals(lang?.Trim(), "zh", StringComparison.OrdinalIgnoreCase) ? "zh" : "id";

    public static async Task<(byte[]? Bytes, string? Error)> ReadBoundedAsync(
        Stream stream,
        long maxBytes = MaxUploadBytes,
        CancellationToken ct = default)
    {
        using var ms = new MemoryStream();
        var buffer = new byte[16 * 1024];
        long total = 0;

        while (true)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length), ct);
            if (read == 0) break;

            total += read;
            if (total > maxBytes)
            {
                return (null, $"Ukuran berkas melebihi batas maksimum {maxBytes / (1024 * 1024)} MB.");
            }

            ms.Write(buffer, 0, read);
        }

        if (total == 0)
        {
            return (null, "Berkas unggahan tidak boleh kosong.");
        }

        return (ms.ToArray(), null);
    }

    public static bool TryValidateUpload(
        string fileName,
        byte[] content,
        bool allowCsv,
        out string? error)
    {
        error = null;
        if (content.Length == 0)
        {
            error = "Berkas unggahan tidak boleh kosong.";
            return false;
        }

        if (content.Length > MaxUploadBytes)
        {
            error = "Ukuran berkas melebihi batas maksimum 5 MB.";
            return false;
        }

        var ext = Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant();
        if (allowCsv)
        {
            if (ext is not (".xlsx" or ".csv" or ".tsv"))
            {
                error = "Format berkas harus .xlsx, .csv, atau .tsv.";
                return false;
            }
        }
        else if (ext != ".xlsx")
        {
            error = "Unggah berkas Excel (.xlsx) yang valid.";
            return false;
        }

        if (ext == ".xlsx")
        {
            return TryValidateXlsxArchive(content, out error);
        }

        if (Array.IndexOf(content, (byte)0) >= 0)
        {
            error = "Berkas CSV/TSV mengandung data biner yang tidak valid.";
            return false;
        }

        return true;
    }

    private static bool TryValidateXlsxArchive(byte[] content, out string? error)
    {
        error = null;
        if (content.Length < 4
            || content[0] != 0x50
            || content[1] != 0x4B
            || content[2] != 0x03
            || content[3] != 0x04)
        {
            error = "Berkas .xlsx tidak memiliki signature ZIP/OpenXML yang valid.";
            return false;
        }

        try
        {
            using var ms = new MemoryStream(content, writable: false);
            using var archive = new ZipArchive(ms, ZipArchiveMode.Read, leaveOpen: false);

            if (archive.Entries.Count == 0 || archive.Entries.Count > MaxZipEntries)
            {
                error = "Struktur arsip Excel tidak valid atau melebihi batas jumlah komponen.";
                return false;
            }

            long totalUncompressed = 0;
            var hasContentTypes = false;

            foreach (var entry in archive.Entries)
            {
                if (entry.FullName.Equals("[Content_Types].xml", StringComparison.OrdinalIgnoreCase))
                {
                    hasContentTypes = true;
                }

                if (entry.Length < 0)
                {
                    error = "Berkas Excel rusak (ukuran komponen tidak valid).";
                    return false;
                }

                totalUncompressed += entry.Length;
                if (totalUncompressed > MaxZipUncompressedBytes)
                {
                    error = "Ukuran dekompresi berkas Excel melebihi batas keamanan (25 MB).";
                    return false;
                }

                if (entry.Length > 100_000)
                {
                    if (entry.CompressedLength <= 0
                        || (double)entry.Length / entry.CompressedLength > MaxCompressionRatio)
                    {
                        error = "Berkas Excel ditolak karena rasio kompresi tidak wajar.";
                        return false;
                    }
                }
            }

            if (!hasContentTypes)
            {
                error = "Berkas .xlsx tidak memiliki struktur OpenXML yang valid.";
                return false;
            }

            return true;
        }
        catch (InvalidDataException)
        {
            error = "Berkas .xlsx rusak atau tidak dapat dibaca sebagai arsip Excel yang valid.";
            return false;
        }
    }
}
