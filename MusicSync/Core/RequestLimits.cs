namespace MusicSync.Core;

public sealed class RequestLimits
{
    public int MaxQueryLength { get; set; } = 200;
    public int MaxUrlLength { get; set; } = 500;
    public int MaxPlaylistItems { get; set; } = 100;
    public int MaxMetadataRefreshFiles { get; set; } = 500;
    public int MaxNotesLength { get; set; } = 2000;
    public int MaxTokenLength { get; set; } = 500;
    public int MaxPageSize { get; set; } = 100;

    public void Clamp()
    {
        MaxQueryLength = Math.Clamp(MaxQueryLength, 1, 2000);
        MaxUrlLength = Math.Clamp(MaxUrlLength, 50, 2000);
        MaxPlaylistItems = Math.Clamp(MaxPlaylistItems, 1, 500);
        MaxMetadataRefreshFiles = Math.Clamp(MaxMetadataRefreshFiles, 1, 2000);
        MaxNotesLength = Math.Clamp(MaxNotesLength, 1, 10000);
        MaxTokenLength = Math.Clamp(MaxTokenLength, 1, 2000);
        MaxPageSize = Math.Clamp(MaxPageSize, 1, 100);
    }
}
