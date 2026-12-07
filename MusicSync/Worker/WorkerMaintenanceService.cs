using Microsoft.EntityFrameworkCore;
using MusicSync.Core;
using MusicSync.Infrastructure;

namespace MusicSync.Worker;

public static class WorkerMaintenanceService
{
    public static async Task<MaintenanceSummary> CleanupAsync(
        MusicSyncDbContext db,
        string stagingDirectory,
        WorkerOptions options,
        CancellationToken ct)
    {
        var retentionDays = Math.Clamp(options.EventRetentionDays, 1, 3650);
        var cleanupHours = Math.Clamp(options.StagingCleanupHours, 1, 8760);
        var eventCutoff = DateTime.UtcNow.AddDays(-retentionDays);
        var removedEvents = await db.DownloadJobEvents
            .Where(item => item.CreatedAt < eventCutoff)
            .ExecuteDeleteAsync(ct);

        var activeJobIds = await db.DownloadJobs
            .Where(job => DownloadJobStatus.Active.Contains(job.Status))
            .Select(job => job.Id)
            .ToListAsync(ct);
        var activePrefixes = activeJobIds.Select(id => id.ToString() + ".").ToArray();
        var removedFiles = 0;
        var cutoff = DateTime.UtcNow.AddHours(-cleanupHours);

        if (Directory.Exists(stagingDirectory))
        {
            foreach (var file in Directory.EnumerateFiles(stagingDirectory, "*", SearchOption.AllDirectories))
            {
                ct.ThrowIfCancellationRequested();
                var name = Path.GetFileName(file);
                if (activePrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal))
                    || File.GetLastWriteTimeUtc(file) >= cutoff)
                    continue;
                File.Delete(file);
                removedFiles++;
            }

            foreach (var directory in Directory.EnumerateDirectories(stagingDirectory, "*", SearchOption.AllDirectories)
                .OrderByDescending(path => path.Length))
            {
                ct.ThrowIfCancellationRequested();
                if (Directory.GetLastWriteTimeUtc(directory) >= cutoff)
                    continue;
                if (!Directory.EnumerateFileSystemEntries(directory).Any())
                    Directory.Delete(directory);
            }
        }

        return new MaintenanceSummary(removedEvents, removedFiles);
    }
}

public sealed record MaintenanceSummary(int RemovedEvents, int RemovedStagingFiles);
