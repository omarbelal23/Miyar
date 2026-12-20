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
    public static string Resolve(string? connectionString, string contentRoot)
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

            var candidates = new[]
            {
                // ../data next to the web root: not served, not part of a deploy.
                Path.GetFullPath(Path.Combine(contentRoot, "..", "data", fileName)),
                Path.GetFullPath(Path.Combine(contentRoot, fileName))
            };

            foreach (var candidate in candidates)
            {
                var directory = Path.GetDirectoryName(candidate);
                if (string.IsNullOrEmpty(directory))
                {
                    continue;
                }

                try
                {
                    Directory.CreateDirectory(directory);

                    // Prove the folder is writable, not merely present.
                    var probe = Path.Combine(directory, ".write-probe");
                    File.WriteAllText(probe, "ok");
                    File.Delete(probe);

                    builder.DataSource = candidate;
                    return builder.ConnectionString;
                }
                catch (Exception)
                {
                    // Try the next candidate; the last one is the original behaviour.
                }
            }
        }
        catch (Exception)
        {
            // A connection string this does not understand is passed through untouched.
        }

        return fallback;
    }
}
