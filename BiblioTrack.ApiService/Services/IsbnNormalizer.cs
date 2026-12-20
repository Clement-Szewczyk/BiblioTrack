namespace BiblioTrack.ApiService.Services;

internal static class IsbnNormalizer
{
    public static string Normalize(string isbn) =>
        string.Concat(isbn.Where(character =>
            !char.IsWhiteSpace(character) && character != '-'))
            .ToUpperInvariant();

    public static bool IsValid(string isbn)
    {
        var normalized = Normalize(isbn);
        return normalized.Length is 10 or 13
            && (normalized[..^1].All(char.IsAsciiDigit)
                && (char.IsAsciiDigit(normalized[^1])
                    || (normalized.Length == 10 && normalized[^1] == 'X')));
    }
}
