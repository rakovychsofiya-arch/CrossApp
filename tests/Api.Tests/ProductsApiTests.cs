using System.Net;
using System.Net.Http.Json;
using Api.Contracts;
using Core.Dto;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Api.Tests;

public sealed class ProductsApiTests : IDisposable
{
    private readonly string _tempDbPath = Path.Combine(Path.GetTempPath(), $"test_app_{Guid.NewGuid():N}.db");
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public ProductsApiTests()
    {
        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureTestServices(services =>
                {
                    services.RemoveAll<DbContextOptions<AppDbContext>>();
                    services.AddDbContext<AppDbContext>(o =>
                        o.UseSqlite($"Data Source={_tempDbPath}"));

                    using var sp = services.BuildServiceProvider();
                    using var scope = sp.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                    db.Database.Migrate();
                });
            });

        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task PostProduct_ReturnsCreated_AndGetByLocation_ReturnsOk()
    {
        // Arrange
        var request = new SaveProductRequest("B-200", "Цегла червона", "шт", 500);

        // Act 1: POST
        var postResponse = await _client.PostAsJsonAsync("/api/products", request);

        // Assert 1
        Assert.Equal(HttpStatusCode.Created, postResponse.StatusCode);
        Assert.NotNull(postResponse.Headers.Location);

        var createdDto = await postResponse.Content.ReadFromJsonAsync<ProductDto>();
        Assert.NotNull(createdDto);
        Assert.Equal("B-200", createdDto.Sku);

        // Act 2: GET за заголовком Location
        var getResponse = await _client.GetAsync(postResponse.Headers.Location);

        // Assert 2
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var fetchedDto = await getResponse.Content.ReadFromJsonAsync<ProductDto>();
        Assert.NotNull(fetchedDto);
        Assert.Equal(createdDto.Id, fetchedDto.Id);
        Assert.Equal("Цегла червона", fetchedDto.Name);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
        SqliteConnection.ClearAllPools();

        if (File.Exists(_tempDbPath)) File.Delete(_tempDbPath);
        if (File.Exists(_tempDbPath + "-shm")) File.Delete(_tempDbPath + "-shm");
        if (File.Exists(_tempDbPath + "-wal")) File.Delete(_tempDbPath + "-wal");
    }
}
