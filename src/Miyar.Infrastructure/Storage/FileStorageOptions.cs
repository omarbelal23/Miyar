namespace Miyar.Infrastructure.Storage;

public class FileStorageOptions
{
    public const string SectionName = "FileStorage";

    /// <summary>Absolute or content-root-relative folder where uploaded files are written.</summary>
    public string RootPath { get; set; } = "wwwroot/uploads";

    /// <summary>URL prefix the files are served from, e.g. /uploads.</summary>
    public string PublicPrefix { get; set; } = "/uploads";
}
