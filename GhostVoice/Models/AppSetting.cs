using LinqToDB.Mapping;

namespace GhostVoice.Models;

[Table("AppSettings")]
public sealed class AppSetting
{
    [Column, PrimaryKey, NotNull]
    public string Key { get; set; } = string.Empty;

    [Column, NotNull]
    public string Value { get; set; } = string.Empty;

    [Column]
    public DateTime UpdatedAt { get; set; }
}
