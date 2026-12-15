using System.Net;
using Web.Contracts;

namespace Web.Services;

public sealed class ProductsApiClient(HttpClient http)
{
    public async Task<List<ProductModel>> ListAsync(CancellationToken ct = default) =>
        await http.GetFromJsonAsync<List<ProductModel>>("api/products", ct) ?? [];

    public async Task<ProductModel?> FindAsync(string id, CancellationToken ct = default)
    {
        using var response = await http.GetAsync($"api/products/{id}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ProductModel>(ct);
    }

    public Task<ApiResult> CreateAsync(ProductModel m, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Post, "api/products", m, ct);

    public Task<ApiResult> UpdateAsync(ProductModel m, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Put, $"api/products/{m.Id}", m, ct);

    public Task<ApiResult> DeleteAsync(string id, CancellationToken ct = default) =>
        SendCoreAsync(HttpMethod.Delete, $"api/products/{id}", content: null, ct);

    private Task<ApiResult> SendAsync(HttpMethod method, string url, ProductModel model, CancellationToken ct) =>
        SendCoreAsync(method, url, JsonContent.Create(model), ct);

    private async Task<ApiResult> SendCoreAsync(HttpMethod method, string url, HttpContent? content, CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url)
            {
                Content = content
            };
            using var response = await http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
                return new ApiResult(true);

            if (response.StatusCode == HttpStatusCode.NotFound)
                return new ApiResult(false, "Запис не знайдено — можливо, його вже видалили.");

            if (response.StatusCode == HttpStatusCode.Conflict)
                return new ApiResult(false, "Конфлікт даних (наприклад, такий артикул вже існує).");

            if (response.StatusCode != HttpStatusCode.BadRequest)
                return new ApiResult(false, $"Сервер повернув помилку {(int)response.StatusCode}.");

            var problem = await response.Content.ReadFromJsonAsync<ValidationProblemResponse>(ct);
            return new ApiResult(
                false,
                problem?.Title ?? "Дані не пройшли перевірку.",
                problem?.Errors);
        }
        catch (HttpRequestException)
        {
            return new ApiResult(false, "Api недоступний. Перевірте, чи запущено src/Api.");
        }
    }
}
