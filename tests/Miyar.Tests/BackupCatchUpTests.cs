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
            Options.Create(new BackupOptions { Directory = directory, Retention = 14, Enabled = true }),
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

    [Fact]
    public async Task Retention_keeps_the_newest_files_and_never_prunes_a_protected_one()
    {
        using var db = new TestDb();
        db.Seed();
        var directory = Path.Combine(Path.GetTempPath(), "miyar-retention-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            // Twelve older files, one of them protected, plus the write that triggers the prune.
            var protectedName = "miyar-backup-20260101-000000.json.gz";
            for (var i = 0; i < 12; i++)
            {
                var name = i == 0 ? protectedName : $"miyar-backup-202601{i + 1:00}-0000{i % 10}0.json.gz";
                var path = Path.Combine(directory, name);
                await File.WriteAllTextAsync(path, "{}");
                File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddDays(-30 + i));
            }

            var service = new BackupService(
                db.Context,
                Options.Create(new BackupOptions { Directory = directory, Retention = 5, Enabled = true, KeepForever = { protectedName } }),
                new TempEnvironment(),
                NullLogger<BackupService>.Instance);

            await service.CreateAsync(CancellationToken.None);

            var names = service.List().Select(f => f.Name).ToList();
            // Five newest plus the protected one, which is outside the count on purpose.
            Assert.Equal(6, names.Count);
            Assert.Contains(protectedName, names);
            Assert.Contains(service.List(), f => f.Protected);
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task A_file_written_today_that_is_already_too_old_still_triggers_a_write()
    {
        // The case that lost the night of 22/23 December: a backup written at 00:48, the process
        // restarted at 02:00, and the old fixed-hour loop then waited a whole day. Staleness alone
        // has to be enough, even though a file from today exists.
        using var db = new TestDb();
        db.Seed();
        var directory = Path.Combine(Path.GetTempPath(), "miyar-stale-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var name = $"miyar-backup-{DateTime.Now:yyyyMMdd-HHmmss}.json.gz";
            var path = Path.Combine(directory, name);
            await File.WriteAllTextAsync(path, "{}");
            var twoHoursAgo = DateTime.UtcNow.AddHours(-2);
            File.SetLastWriteTimeUtc(path, twoHoursAgo);
            Assert.Equal(DateTime.Now.Date, File.GetLastWriteTime(path).Date);

            var service = Build(db, directory);
            Assert.Single(service.List());

            // One hour is the age limit here, so a two-hour-old file is due - and it is due because
            // of its age, not because nothing was written today.
            var written = await service.CreateIfDueAsync(TimeSpan.FromHours(1), CancellationToken.None, TimeSpan.Zero);
            Assert.NotNull(written);

            // The file name is minute-precise, so a second write inside the same minute replaces the
            // first rather than adding a file; what proves the write is the new timestamp.
            var newest = Assert.Single(service.List());
            Assert.True(newest.ModifiedUtc > DateTimeOffset.UtcNow.AddMinutes(-1));
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }
}
