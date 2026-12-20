namespace BiblioTrack.Contracts;

/// <summary>Describes a CSV row that could not be imported.</summary>
public sealed record CsvBookImportIssue(int RowNumber, string Isbn, string Message);
