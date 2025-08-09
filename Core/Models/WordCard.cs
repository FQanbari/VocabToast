namespace VocabToast.Core.Models;

public class WordCard
{
    public string Id { get; set; } = string.Empty;   // stable key; default: Word lowercased
    public string Word { get; set; } = string.Empty;
    public string PartOfSpeech { get; set; } = string.Empty;
    public string Phonetic { get; set; } = string.Empty;
    public string Definition { get; set; } = string.Empty;
    public string Example { get; set; } = string.Empty;
}
public class ReviewProgress
{
    public string WordId { get; set; } = string.Empty;
    public int Seen { get; set; }
    public DateTime? LastSeenAt { get; set; }
    public DateTime? ReadAt { get; set; }
    public DateTime? SnoozeUntil { get; set; }
}
