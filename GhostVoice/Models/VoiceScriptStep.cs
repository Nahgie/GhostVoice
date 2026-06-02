using CommunityToolkit.Mvvm.ComponentModel;
using LinqToDB.Mapping;

namespace GhostVoice.Models;

[Table("Steps")]
public sealed class VoiceScriptStep : ObservableObject
{
    private string audioStatusText = "음성 확인 필요";

    [Column, PrimaryKey, Identity]
    public int Id { get; set; }

    [Column]
    public int ProfileId { get; set; }

    [Column]
    public int SortOrder { get; set; }

    [Column, NotNull]
    public string Title { get; set; } = string.Empty;

    [Column, NotNull]
    public string ScriptText { get; set; } = string.Empty;

    [Column, NotNull]
    public string OriginalScriptText { get; set; } = string.Empty;

    [Column]
    public bool AutoPlayNext { get; set; }

    [Column]
    public DateTime CreatedAt { get; set; }

    [Column]
    public DateTime UpdatedAt { get; set; }

    [NotColumn]
    public string AudioStatusText
    {
        get => audioStatusText;
        set => SetProperty(ref audioStatusText, value);
    }
}
