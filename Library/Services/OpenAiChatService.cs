using Library.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Library.Services
{
    public class OpenAiChatService
    {
        private const string Endpoint = "https://api.openai.com/v1/chat/completions";
        private const string Model = "gpt-4o-mini";
        private static readonly HttpClient HttpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(90)
        };

        public async Task<string> GetReplyAsync(
            IEnumerable<BookModel> books,
            IReadOnlyCollection<ChatMessage> conversation,
            CancellationToken cancellationToken = default)
        {
            var bookContext = string.Join(
                Environment.NewLine,
                books.Select(book =>
                    $"- {book.Title} | Autor: {book.Author} | Gen: {book.Genre} | " +
                    $"Preț: {book.Price.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)} | " +
                    $"Disponibilă: {(book.IsAvailable ? "da" : "nu")}"));

            var messages = new List<object>
            {
                new
                {
                    role = "system",
                    content = "Ești un asistent AI pentru o bibliotecă și poți răspunde și la întrebări generale care nu aparțin catalogului. " +
                              "Răspunde în limba utilizatorului, concis și util. Folosește catalogul ca sursă principală pentru întrebări " +
                              "despre titluri, autorii, genuri, prețuri și disponibilitate din colecția bibliotecii. Dacă informația despre o carte " +
                              "nu apare în catalog, poți totuși răspunde folosind cunoștințele tale generale despre carte, dar menționează că informația " +
                              "este despre carte în sine și nu provine din catalogul bibliotecii. Nu inventa detalii și, dacă există incertitudine, " +
                              "oferă o formulare prudentă. Poți recomanda cărți din catalog folosind autorul, genul și disponibilitatea. Nu pretinde că " +
                              "o carte este disponibilă dacă catalogul spune contrariul. Pentru întrebări generale, oferă răspunsuri normale bazate pe " +
                              "cunoștințele tale generale și cere clarificări dacă titlul sau contextul sunt ambigue.\n\n" +
                              "Catalogul bibliotecii:\n" + (string.IsNullOrWhiteSpace(bookContext) ? "(catalog gol)" : bookContext)
                }
            };
            messages.AddRange(conversation.Select(message => new
            {
                role = message.Role,
                content = message.Content
            }));

            return await SendChatCompletionAsync(messages, cancellationToken);
        }

        public async Task<string> GetBookSummaryAsync(
            BookModel book,
            CancellationToken cancellationToken = default)
        {
            var messages = new List<object>
            {
                new
                {
                    role = "system",
                    content = "Scrie în limba română un rezumat concis al cărții solicitate. " +
                              "Dacă nu poți identifica în mod fiabil cartea sau conținutul ei doar din informațiile furnizate, " +
                              "spune clar acest lucru și nu inventa detalii."
                },
                new
                {
                    role = "user",
                    content = $"Generează un rezumat pentru cartea „{book.Title}”, de {book.Author}. " +
                              $"Gen: {book.Genre}."
                }
            };

            return await SendChatCompletionAsync(messages, cancellationToken);
        }

        private static async Task<string> SendChatCompletionAsync(
            List<object> messages,
            CancellationToken cancellationToken)
        {
            var apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY");
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                throw new InvalidOperationException(
                    "Variabila de mediu OPENAI_API_KEY nu este configurată. Adaug-o în Windows și repornește aplicația.");
            }

            using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            request.Content = new StringContent(
                JsonSerializer.Serialize(new { model = Model, messages }),
                Encoding.UTF8,
                "application/json");

            using var response = await HttpClient.SendAsync(request, cancellationToken);
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                string? apiError = null;
                try
                {
                    using var errorDocument = JsonDocument.Parse(responseBody);
                    if (errorDocument.RootElement.TryGetProperty("error", out var error) &&
                        error.TryGetProperty("message", out var message))
                    {
                        apiError = message.GetString();
                    }
                }
                catch (JsonException)
                {
                    // Keep the HTTP status when the server does not return a standard JSON error.
                }

                throw new HttpRequestException(
                    string.IsNullOrWhiteSpace(apiError)
                        ? $"OpenAI a returnat eroarea HTTP {(int)response.StatusCode}."
                        : $"OpenAI: {apiError}",
                    null,
                    response.StatusCode);
            }

            using var document = JsonDocument.Parse(responseBody);
            if (!document.RootElement.TryGetProperty("choices", out var choices) ||
                choices.ValueKind != JsonValueKind.Array ||
                choices.GetArrayLength() == 0 ||
                !choices[0].TryGetProperty("message", out var messageElement) ||
                !messageElement.TryGetProperty("content", out var contentElement))
            {
                throw new InvalidOperationException("Răspunsul OpenAI nu conține un mesaj valid.");
            }

            var reply = contentElement.GetString();

            if (string.IsNullOrWhiteSpace(reply))
            {
                throw new InvalidOperationException("OpenAI a returnat un răspuns gol.");
            }

            return reply;
        }
    }
}
