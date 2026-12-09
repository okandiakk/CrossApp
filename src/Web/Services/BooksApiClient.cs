using System.Net;
using System.Net.Http.Json;
using Web.Contracts;
namespace Web.Services;

public sealed class BooksApiClient(HttpClient http)
{
    public async Task<List<BookModel>> ListAsync(string? author = null, CancellationToken ct = default)
    {
        var url = "api/books?pageSize=50";
        if (!string.IsNullOrWhiteSpace(author)) url += "&author=" + Uri.EscapeDataString(author);
        var page = await http.GetFromJsonAsync<PagedResponse<BookModel>>(url, ct);
        return page?.Items ?? [];
    }

    public async Task<BookModel?> GetAsync(string id, CancellationToken ct = default)
    {
        var response = await http.GetAsync($"api/books/{Uri.EscapeDataString(id)}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;   // "немає такого", не виняток
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<BookModel>(ct);
    }

    public Task<ApiResult> CreateAsync(BookModel m, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Post, "api/books", m, ct);

    public Task<ApiResult> UpdateAsync(BookModel m, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Put, $"api/books/{Uri.EscapeDataString(m.Id)}", m, ct);

    private async Task<ApiResult> SendAsync(HttpMethod method, string url, BookModel model, CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url) { Content = JsonContent.Create(model) };
            using var response = await http.SendAsync(request, ct);
            if (response.IsSuccessStatusCode) return new ApiResult(true);
            if (response.StatusCode == HttpStatusCode.NotFound)
                return new ApiResult(false, "Запис не знайдено — можливо, його вже видалили.");
            if (response.StatusCode == HttpStatusCode.Conflict)
            {
                var p = await response.Content.ReadFromJsonAsync<ProblemResponse>(ct);
                return new ApiResult(false, p?.Detail ?? "Конфлікт даних.");
            }
            if (response.StatusCode != HttpStatusCode.BadRequest)
                return new ApiResult(false, $"Сервер повернув {(int)response.StatusCode}.");
            var problem = await response.Content.ReadFromJsonAsync<ValidationProblemResponse>(ct);
            return new ApiResult(false, problem?.Title ?? "Дані не пройшли перевірку.", problem?.Errors);
        }
        catch (HttpRequestException)
        {
            return new ApiResult(false, "Api недоступний. Перевірте, чи запущено src/Api.");
        }
    }
}