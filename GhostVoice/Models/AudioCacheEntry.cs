using LinqToDB.Mapping;

namespace GhostVoice.Models;

[Table("AudioCache")]
public sealed class AudioCacheEntry
{
    [Column, PrimaryKey, NotNull]
    public string CacheKey { get; set; } = string.Empty;

    [Column, NotNull]
    public string LanguageCode { get; set; } = string.Empty;

    [Column, NotNull]
    public string VoiceName { get; set; } = string.Empty;

    [Column, NotNull]
    public string TextHash { get; set; } = string.Empty;

    [Column, NotNull]
    public string AudioFormat { get; set; } = string.Empty;

    [Column, NotNull]
    public byte[] AudioBlob { get; set; } = [];

    [Column]
    public DateTime CreatedAt { get; set; }

    [Column]
    public DateTime UpdatedAt { get; set; }
}
