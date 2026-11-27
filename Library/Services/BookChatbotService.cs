using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Library.Models;
using Microsoft.Data.Sqlite;

namespace Library.Services;

public class BookChatbotService
{
    private readonly string _connectionString;

    public BookChatbotService(string connectionString)
    {
        _connectionString = connectionString;
    }

    public string Answer(string question)
    {
        var normalizedQuestion = Normalize(question);

        if (normalizedQuestion.Contains("cate") || normalizedQuestion.Contains("cati") ||
            normalizedQuestion.Contains("numar") || normalizedQuestion.Contains("total"))
        {
            return CountBooks(normalizedQuestion.Contains("disponibil"));
        }

        if (normalizedQuestion.Contains("ieftin") || normalizedQuestion.Contains("pret minim") ||
            normalizedQuestion.Contains("mai ieftin"))
        {
            return GetCheapestBook();
        }

        if (normalizedQuestion.Contains("disponibil") || normalizedQuestion.Contains("in stoc"))
        {
            return GetBooks("SELECT * FROM BOOKS WHERE IS_AVAILABLE = 1 ORDER BY TITLE",
                "Nu există cărți disponibile în bibliotecă.");
        }

        var genre = ExtractValue(question, @"\bgen(?:ul)?\s+(.+)$");
        if (genre is not null)
        {
            return GetBooks("SELECT * FROM BOOKS WHERE GENRE LIKE $value ORDER BY TITLE",
                $"Nu am găsit cărți din genul „{genre}”.", genre);
        }

        var author = ExtractValue(question, @"\bautor(?:ul)?\s+(.+)$")
            ?? ExtractValue(question, @"\bscrise\s+de\s+(.+)$")
            ?? ExtractValue(question, @"\bc[aă]rți(?:le)?\s+(?:avem\s+)?de\s+(.+)$");
        if (author is not null)
        {
            return GetBooks("SELECT * FROM BOOKS WHERE AUTHOR LIKE $value ORDER BY TITLE",
                $"Nu am găsit cărți de autorul „{author}”.", author);
        }

        return "Pot răspunde la întrebări precum: „Ce cărți avem de autorul X?”, „Ce cărți sunt disponibile?”, „Care este cea mai ieftină carte?”, „Ce cărți avem din genul Fantasy?” sau „Câte cărți sunt în bibliotecă?”";
    }

    private string CountBooks(bool availableOnly)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        var query = availableOnly
            ? "SELECT COUNT(*) FROM BOOKS WHERE IS_AVAILABLE = 1"
            : "SELECT COUNT(*) FROM BOOKS";
        using var command = new SqliteCommand(query, connection);
        var count = Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);

        return availableOnly
            ? $"În bibliotecă sunt {count} cărți disponibile."
            : $"În bibliotecă sunt {count} cărți în total.";
    }

    private string GetCheapestBook()
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var command = new SqliteCommand(
            "SELECT * FROM BOOKS ORDER BY PRICE ASC, TITLE ASC LIMIT 1", connection);
        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return "Biblioteca nu conține nicio carte.";
        }

        return $"Cea mai ieftină carte este „{reader["TITLE"]}” de {reader["AUTHOR"]}, la {Convert.ToDecimal(reader["PRICE"], CultureInfo.InvariantCulture):0.00} lei.";
    }

    private string GetBooks(string query, string emptyMessage, string? value = null)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var command = new SqliteCommand(query, connection);
        if (value is not null)
        {
            command.Parameters.AddWithValue("$value", $"%{value}%");
        }

        using var reader = command.ExecuteReader();
        var books = new List<BookModel>();
        while (reader.Read())
        {
            books.Add(new BookModel
            {
                BookId = Convert.ToInt32(reader["BOOK_ID"], CultureInfo.InvariantCulture),
                Title = Convert.ToString(reader["TITLE"], CultureInfo.InvariantCulture) ?? string.Empty,
                Author = Convert.ToString(reader["AUTHOR"], CultureInfo.InvariantCulture) ?? string.Empty,
                Genre = Convert.ToString(reader["GENRE"], CultureInfo.InvariantCulture) ?? string.Empty,
                Price = Convert.ToDecimal(reader["PRICE"], CultureInfo.InvariantCulture),
                IsAvailable = Convert.ToBoolean(reader["IS_AVAILABLE"], CultureInfo.InvariantCulture)
            });
        }

        if (books.Count == 0)
        {
            return emptyMessage;
        }

        var response = new StringBuilder($"Am găsit {books.Count} cărți:");
        foreach (var book in books)
        {
            response.AppendLine();
            response.Append($"• {book.Title} — {book.Author} ({book.Genre}), {book.Price:0.00} lei, ");
            response.Append(book.IsAvailable ? "disponibilă" : "indisponibilă");
        }

        return response.ToString();
    }

    private static string? ExtractValue(string question, string pattern)
    {
        var match = Regex.Match(question, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (!match.Success)
        {
            return null;
        }

        var value = match.Groups[1].Value.Trim().TrimEnd('?', '.', '!', ',');
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private static string Normalize(string value)
    {
        var decomposed = value.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var normalized = new StringBuilder(decomposed.Length);
        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                normalized.Append(character);
            }
        }

        return normalized.ToString();
    }
}
