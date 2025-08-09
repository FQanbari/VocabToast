using VocabToast.Core.Models;

namespace VocabToast.Core.Abstractions;

public interface IVocabSource
{
    IReadOnlyList<WordCard> GetAll();
}
public interface IStateStore
{
    // Load/save entire state snapshot (simple file today, DB tomorrow)
    Dictionary<string, ReviewProgress> Load();
    void Save(Dictionary<string, ReviewProgress> state);
}