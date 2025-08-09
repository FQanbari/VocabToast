using ClosedXML.Excel;
using VocabToast.Core.Abstractions;
using VocabToast.Core.Models;

namespace VocabToast.Infra.Vocab;

public class ExcelVocabSource : IVocabSource
{
    private readonly string _path;
    public ExcelVocabSource(string path) { _path = path; }

    public IReadOnlyList<WordCard> GetAll()
    {
        var list = new List<WordCard>();
        using var wb = new XLWorkbook(_path);
        var ws = wb.Worksheet(1);
        var header = ws.Row(1);

        int Col(string name) => header.Cells().First(c =>
            (c.GetString() ?? string.Empty).Trim()
                .Equals(name, StringComparison.OrdinalIgnoreCase)).Address.ColumnNumber;

        int wCol = Col("Word");
        int pCol = Col("PartOfSpeech");
        int phCol = Col("Phonetic");
        int dCol = Col("Definition");
        int eCol = Col("Example");

        int last = ws.LastRowUsed().RowNumber();
        for (int r = 2; r <= last; r++)
        {
            var row = ws.Row(r);
            var word = row.Cell(wCol).GetString().Trim();
            if (string.IsNullOrWhiteSpace(word)) continue;
            list.Add(new WordCard
            {
                Id = word.ToLowerInvariant(),
                Word = word,
                PartOfSpeech = row.Cell(pCol).GetString().Trim(),
                Phonetic = row.Cell(phCol).GetString().Trim(),
                Definition = row.Cell(dCol).GetString().Trim(),
                Example = row.Cell(eCol).GetString().Trim(),
            });
        }
        return list;
    }
}