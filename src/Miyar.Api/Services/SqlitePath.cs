using Microsoft.Data.Sqlite;

namespace Miyar.Api.Services;

/// <summary>
/// Puts the SQLite file somewhere a deploy cannot touch.
///
/// A relative "Data Source=miyar.db" resolves against the working directory, which on the host is
/// the folder the application is extracted into. Every deploy therefore sits on top of the live
/// database, and one careless upload that includes a .db file replaces it. This resolves the file
/// to a sibling folder of the web root first, which is outside both the served folder and the
/// deploy payload, and falls back to the original location if that folder cannot be written.
/// </summary>
public static class SqlitePath
{
    // Resolved once per process. The options lambda runs for every DbContext, and a filesystem
    // probe on every request is both wasted work and a source of spurious failures under load.
    private static readonly object Gate = new();
    private static string? _resolved;

    public static string Resolve(string? connectionString, string contentRoot)
    {
        lock (Gate)
        {
            return _resolved ??= ResolveOnce(connectionString, contentRoot);
        }
    }

    private static string ResolveOnce(string? connectionString, string contentRoot)
    {
        var fallback = string.IsNullOrWhiteSpace(connectionString) ? "Data Source=miyar.db" : connectionString;

        try
        {
            var builder = new SqliteConnectionStringBuilder(fallback);
            var fileName = builder.DataSource;

            if (string.IsNullOrWhiteSpace(fileName) || Path.IsPathRooted(fileName))
            {
                return fallback;
            }

            // One place, one file. The register lives in ../data next to the web root: not served,
            // not part of a deploy. There is deliberately NO fallback to the copy inside the web
            // root, because a silent fallback swaps the register for an older database and looks
            // exactly like the app working - which is how a 444-device register disappeared once.
            var preferred = Path.GetFullPath(Path.Combine(contentRoot, "..", "data", fileName));
            var webRootCopy = Path.GetFullPath(Path.Combine(contentRoot, fileName));
            var directory = Path.GetDirectoryName(preferred);

            if (string.IsNullOrEmpty(directory))
            {
                return fallback;
            }

            try
            {
                Directory.CreateDirectory(directory);

                // Prove the folder is writable, not merely present.
                var probe = Path.Combine(directory, ".write-probe");
                File.WriteAllText(probe, "ok");
                File.Delete(probe);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    $"Miyar cannot use its database file '{preferred}': the folder '{directory}' is not writable ({ex.Message}). "
                    + $"It will not fall back to '{webRootCopy}', because that would silently serve a different register. "
                    + "Fix the folder's permissions and start the app again.", ex);
            }

            builder.DataSource = preferred;
            return builder.ConnectionString;
        }
        catch (InvalidOperationException)
        {
            throw;
        }
        catch (Exception)
        {
            // A connection string this does not understand is passed through untouched.
            return fallback;
        }
    }
}
