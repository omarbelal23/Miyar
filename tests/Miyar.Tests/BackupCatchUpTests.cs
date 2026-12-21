using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Miyar.Infrastructure.Backups;
using Xunit;

namespace Miyar.Tests;

public class BackupCatchUpTests
{
    private sealed class TempEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Test";
        public string ApplicationName { get; set; } = "Miyar.Tests";
        public string ContentRootPath { get; set; } = Path.GetTempPath();
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private static BackupService Build(TestDb db, string directory) =>
        new(db.Context,
            Options.Create(new BackupOptions { Directory = directory, Retention = 14, HourLocal = 2, Enabled = true }),
            new TempEnvironment(),
            NullLogger<BackupService>.Instance);

    [Fact]
    public async Task A_catch_up_runs_when_the_newest_backup_is_old_and_not_when_it_is_fresh()
    {
        using var db = new TestDb();
        db.Seed();
        var directory = Path.Combine(Path.GetTempPath(), "miyar-catchup-" + Guid.NewGuid().ToString("N"));
        try
        {
            var service = Build(db, directory);

            var first = await service.CreateIfDueAsync(TimeSpan.FromHours(6), CancellationToken.None, TimeSpan.Zero);
            Assert.NotNull(first);
            Assert.Single(service.List());

            // A second call inside the window does nothing.
            var second = await service.CreateIfDueAsync(TimeSpan.FromHours(6), CancellationToken.None, TimeSpan.Zero);
            Assert.Null(second);
            Assert.Single(service.List());

            // With a zero window the newest file is already too old, so it writes again.
            var third = await service.CreateIfDueAsync(TimeSpan.Zero, CancellationToken.None, TimeSpan.Zero);
            Assert.NotNull(third);

            // Two backups inside the same minute share a file name (the name is minute-precise),
            // so the second replaces the first rather than adding a file.
            Assert.Single(service.List());
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }
}
