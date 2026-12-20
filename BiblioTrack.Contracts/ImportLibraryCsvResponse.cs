namespace BiblioTrack.Contracts;

/// <summary>Summarizes the result of importing books from a CSV file.</summary>
public sealed record ImportLibraryCsvResponse(
    int ImportedCount,
    int AlreadyInLibraryCount,
    IReadOnlyList<CsvBookImportIssue> NotFoundBooks,
    IReadOnlyList<CsvBookImportIssue> InvalidRows,
    IReadOnlyList<CsvBookImportIssue> FailedRows);
