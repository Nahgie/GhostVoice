using LinqToDB.Mapping;

namespace GhostVoice.Models;

[Table("Profiles")]
public sealed class VoiceProfile
{
    [Column, PrimaryKey, Identity]
    public int Id { get; set; }

    [Column, NotNull]
    public string Name { get; set; } = string.Empty;

    [Column, NotNull]
    public string LanguageCode { get; set; } = string.Empty;

    [Column, NotNull]
    public string LanguageName { get; set; } = string.Empty;

    [Column, NotNull]
    public string VoiceName { get; set; } = string.Empty;

    [Column]
    public DateTime CreatedAt { get; set; }

    [Column]
    public DateTime UpdatedAt { get; set; }
}
