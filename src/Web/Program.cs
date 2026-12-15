using Web.Components;
using Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Додаємо сервіси Blazor Interactive Server
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Реєстрація типізованого HttpClient з адресою з appsettings.json
var apiBaseUrl = builder.Configuration["Api:BaseUrl"]
    ?? throw new InvalidOperationException("Не задано Api:BaseUrl");

builder.Services.AddHttpClient<ProductsApiClient>(c =>
    c.BaseAddress = new Uri(apiBaseUrl));

var app = builder.Build();

// Налаштування конвеєра HTTP-запитів
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
