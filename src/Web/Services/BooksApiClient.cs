using System.Net;
using System.Net.Http.Json;
using Library.Contracts;
using Web.Contracts;
namespace Web.Services;

public sealed class BooksApiClient(HttpClient http)
{
    public async Task<List<BookModel>> ListAsync(string? search = null, string? sort = null, CancellationToken ct = default)
    {
        var url = "api/books?pageSize=50";
        if (!string.IsNullOrWhiteSpace(search)) url += "&search=" + Uri.EscapeDataString(search);
        if (!string.IsNullOrWhiteSpace(sort))   url += "&sort=" + Uri.EscapeDataString(sort);
        var page = await http.GetFromJsonAsync<PagedResponse<BookResponse>>(url, ct);
        return page?.Items.Select(BookModel.From).ToList() ?? [];
    }
    
    public async Task<ApiResult> DeleteAsync(string id, CancellationToken ct = default)
    {
        try
        {
            using var response = await http.DeleteAsync($"api/books/{Uri.EscapeDataString(id)}", ct);
            if (response.IsSuccessStatusCode) return new ApiResult(true);
            if (response.StatusCode == HttpStatusCode.NotFound)
                return new ApiResult(true, "Запис уже було видалено.");   // мета досягнута
            return new ApiResult(false, $"Сервер повернув {(int)response.StatusCode}.");
        }
        catch (HttpRequestException)
        {
            return new ApiResult(false, "Api недоступний. Перевірте, чи запущено src/Api.");
        }
    }

    public async Task<BookModel?> GetAsync(string id, CancellationToken ct = default)
    {
        var response = await http.GetAsync($"api/books/{Uri.EscapeDataString(id)}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;   // "немає такого", не виняток
        response.EnsureSuccessStatusCode();
        var book = await response.Content.ReadFromJsonAsync<BookResponse>(ct);
        return book is null ? null : BookModel.From(book);
    }

    public Task<ApiResult> CreateAsync(BookModel m, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Post, "api/books", m, ct);

    public Task<ApiResult> UpdateAsync(BookModel m, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Put, $"api/books/{Uri.EscapeDataString(m.Id)}", m, ct);

    private async Task<ApiResult> SendAsync(HttpMethod method, string url, BookModel model, CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url) { Content = JsonContent.Create(model.ToRequest()) };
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
            return new ApiResult(false, "Дані не пройшли перевірку.", problem?.Errors);
        }
        catch (HttpRequestException)
        {
            return new ApiResult(false, "Api недоступний. Перевірте, чи запущено src/Api.");
        }
    }
}