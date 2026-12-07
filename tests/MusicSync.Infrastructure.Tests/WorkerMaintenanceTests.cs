using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MusicSync.Core;
using MusicSync.Infrastructure;
using MusicSync.Worker;
using Xunit;

namespace MusicSync.Infrastructure.Tests;

public sealed class WorkerMaintenanceTests : IAsyncLifetime, IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "musicsync-maintenance-" + Guid.NewGuid().ToString("N"));
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private MusicSyncDbContext _db = null!;

    public async Task InitializeAsync()
    {
        Directory.CreateDirectory(_root);
        await _connection.OpenAsync();
        _db = new MusicSyncDbContext(new DbContextOptionsBuilder<MusicSyncDbContext>().UseSqlite(_connection).Options);
        await _db.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, true);
    }

    [Fact]
    public async Task Cleanup_RemovesOldEventsAndStagingFilesButKeepsActiveFiles()
    {
        var oldEvent = new DownloadJobEvent { JobId = 1, Type = "job.done", Status = "Done", CreatedAt = DateTime.UtcNow.AddDays(-40) };
        _db.DownloadJobEvents.Add(oldEvent);
        var active = new Track { RecordingMbid = Guid.NewGuid(), Title = "Active", ArtistName = "Artist" };
        _db.Tracks.Add(active);
        await _db.SaveChangesAsync();
        _db.DownloadJobs.Add(new DownloadJob { TrackId = active.Id, Status = DownloadJobStatus.Downloading });
        await _db.SaveChangesAsync();

        var activePath = Path.Combine(_root, "1.source");
        var stalePath = Path.Combine(_root, "old.mp3");
        await File.WriteAllTextAsync(activePath, "active");
        await File.WriteAllTextAsync(stalePath, "stale");
        File.SetLastWriteTimeUtc(activePath, DateTime.UtcNow.AddDays(-2));
        File.SetLastWriteTimeUtc(stalePath, DateTime.UtcNow.AddDays(-2));

        var result = await WorkerMaintenanceService.CleanupAsync(_db, _root, new WorkerOptions { StagingCleanupHours = 24, EventRetentionDays = 30 }, CancellationToken.None);

        Assert.Equal(1, result.RemovedEvents);
        Assert.True(File.Exists(activePath));
        Assert.False(File.Exists(stalePath));
    }
}
