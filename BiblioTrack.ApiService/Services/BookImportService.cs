using System.Text;
using BiblioTrack.Contracts;
using Microsoft.VisualBasic.FileIO;

namespace BiblioTrack.ApiService.Services;

public sealed class BookImportService(
    IGoogleBooksService googleBooks,
    IBookService books,
    ILogger<BookImportService> logger) : IBookImportService
{
    private const int MaximumRows = 500;

    public async Task<ImportLibraryCsvResponse> ImportCsvAsync(
        Guid userId,
        string? username,
        string? email,
        Stream csvStream,
        CancellationToken cancellationToken)
    {
        var rows = ReadRows(csvStream);
        var importedCount = 0;
        var alreadyInLibraryCount = 0;
        var notFoundBooks = new List<CsvBookImportIssue>();
        var invalidRows = new List<CsvBookImportIssue>();
        var failedRows = new List<CsvBookImportIssue>();
        var processedIsbns = new HashSet<string>(StringComparer.Ordinal);

        foreach (var row in rows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var isbn = row.Isbn.Trim();
            var normalizedIsbn = IsbnNormalizer.Normalize(isbn);
            if (normalizedIsbn.Length == 0)
            {
                invalidRows.Add(new CsvBookImportIssue(
                    row.RowNumber,
                    isbn,
                    "Le code ISBN est vide."));
                continue;
            }

            if (!IsbnNormalizer.IsValid(isbn))
            {
                invalidRows.Add(new CsvBookImportIssue(
                    row.RowNumber,
                    isbn,
                    "Le code ISBN doit contenir 10 ou 13 chiffres (X autorisé en ISBN-10)."));
                continue;
            }

            if (!processedIsbns.Add(normalizedIsbn))
            {
                continue;
            }

            BookSearchResult? book;
            try
            {
                book = await googleBooks.GetByIsbnAsync(isbn, cancellationToken);
            }
            catch (HttpRequestException exception)
            {
                logger.LogWarning(
                    exception,
                    "Google Books lookup failed for CSV row {RowNumber}.",
                    row.RowNumber);
                failedRows.Add(new CsvBookImportIssue(
                    row.RowNumber,
                    isbn,
                    "La recherche Google Books a échoué. Cette ligne n’a pas été importée et peut être réessayée."));
                continue;
            }
            catch (System.Text.Json.JsonException exception)
            {
                logger.LogWarning(
                    exception,
                    "Google Books returned an invalid response for CSV row {RowNumber}.",
                    row.RowNumber);
                failedRows.Add(new CsvBookImportIssue(
                    row.RowNumber,
                    isbn,
                    "La réponse de Google Books est invalide. Cette ligne n’a pas été importée et peut être réessayée."));
                continue;
            }

            if (book is null)
            {
                notFoundBooks.Add(new CsvBookImportIssue(
                    row.RowNumber,
                    isbn,
                    "Aucun livre correspondant n’a été trouvé dans Google Books."));
                continue;
            }

            var result = await books.AddToLibraryAsync(
                userId,
                username,
                email,
                new AddBookToLibraryRequest
                {
                    GoogleBooksId = book.GoogleBooksId,
                    Title = book.Title,
                    Author = book.Author,
                    Isbn = book.Isbn,
                    Publisher = book.Publisher,
                    PublicationYear = book.PublicationYear,
                    CoverUrl = book.CoverUrl,
                    PageCount = book.PageCount
                },
                cancellationToken);

            if (result.AlreadyInLibrary)
            {
                alreadyInLibraryCount++;
            }
            else
            {
                importedCount++;
            }
        }

        return new ImportLibraryCsvResponse(
            importedCount,
            alreadyInLibraryCount,
            notFoundBooks,
            invalidRows,
            failedRows);
    }

    private static IReadOnlyList<CsvRow> ReadRows(Stream csvStream)
    {
        using var parser = new TextFieldParser(csvStream, Encoding.UTF8, detectEncoding: true, leaveOpen: true)
        {
            TextFieldType = FieldType.Delimited,
            HasFieldsEnclosedInQuotes = true,
            TrimWhiteSpace = false
        };
        parser.SetDelimiters(",", ";");

        string[] headers;
        try
        {
            headers = parser.ReadFields()
                ?? throw new CsvImportException("Le fichier CSV est vide.");
        }
        catch (MalformedLineException)
        {
            throw new CsvImportException("L’en-tête du fichier CSV est mal formé.");
        }

        var isbnColumn = Array.FindIndex(headers, header =>
        {
            var normalized = NormalizeHeader(header);
            return normalized is "isbn" or "codeisbn";
        });
        var titleColumn = Array.FindIndex(headers, header =>
            NormalizeHeader(header) is "titre" or "title");
        if (isbnColumn < 0 || titleColumn < 0)
        {
            throw new CsvImportException(
                "Le CSV doit contenir les colonnes « code ISBN » et « titre ».");
        }

        var rows = new List<CsvRow>();
        var rowNumber = 1;
        while (!parser.EndOfData)
        {
            string[]? fields;
            try
            {
                fields = parser.ReadFields();
            }
            catch (MalformedLineException)
            {
                throw new CsvImportException(
                    $"La ligne {parser.ErrorLineNumber} du fichier CSV est mal formée.");
            }

            rowNumber++;
            if (fields is null || fields.All(string.IsNullOrWhiteSpace))
            {
                continue;
            }

            if (rows.Count >= MaximumRows)
            {
                throw new CsvImportException(
                    $"Le fichier CSV ne peut pas contenir plus de {MaximumRows} lignes de livres.");
            }

            if (isbnColumn >= fields.Length)
            {
                rows.Add(new CsvRow(rowNumber, string.Empty));
                continue;
            }

            rows.Add(new CsvRow(rowNumber, fields[isbnColumn]));
        }

        return rows;
    }

    private static string NormalizeHeader(string header) =>
        string.Concat(header.Where(char.IsAsciiLetterOrDigit)).ToLowerInvariant();

    private sealed record CsvRow(int RowNumber, string Isbn);
}
