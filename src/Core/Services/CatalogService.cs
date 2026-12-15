namespace Core.Services;

using Core.Abstractions;
using Core.Domain;
using Core.Events;

public sealed class CatalogService
{
    private readonly ICatalogStore _store;
    private readonly IEnumerable<INotificationSink> _sinks;

    public CatalogService(ICatalogStore store, IEnumerable<INotificationSink> sinks)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _sinks = sinks ?? throw new ArgumentNullException(nameof(sinks));
    }

    private void NotifySinks(string message)
    {
        foreach (var sink in _sinks)
        {
            sink.Notify(message);
        }
    }

    // Подія зміни каталогу
    public event EventHandler<CatalogChangedEventArgs>? Changed;

    private void OnChanged(Product p, CatalogChangeKind kind, int delta) =>
        Changed?.Invoke(this, new CatalogChangedEventArgs(p.Id, kind, delta, p.Quantity));

    public Product Add(string sku, string name, string unit, int quantity)
    {
        var product = Product.Create(Guid.NewGuid().ToString("N")[..8], sku, name, unit, quantity);
        _store.Add(product);

        // Викликаємо подію ПІСЛЯ успішного додавання
        OnChanged(product, CatalogChangeKind.Added, quantity);
        return product;
    }

    public void Receive(string id, int quantity)
    {
        var product = _store.GetById(id)
                    ?? throw new InvalidOperationException($"Немає запису з id={id}.");

        // Якщо інваріант у сутності кине виняток, рядок нижче зупинить виконання, 
        // і подія OnChanged НЕ спрацює!
        product.RegisterArrival(quantity);
        _store.Update(product);

        OnChanged(product, CatalogChangeKind.Received, quantity);
    }

    // Використання Func замість події, коли потрібно отримати результат (фільтрація)
    public IReadOnlyList<Product> FindAll(Func<Product, bool> predicate) =>
        _store.List().Where(predicate).ToList();

    public async Task<int> ImportAsync(ICatalogImporter importer, string path, CancellationToken ct = default)
    {
        var items = await importer.LoadAsync(path, ct);
        var added = 0;

        foreach (var item in items)
        {
            ct.ThrowIfCancellationRequested();

            // Ідемпотентність: якщо товар вже є на складі, пропускаємо
            if (_store.GetById(item.Id) is not null)
                continue;

            _store.Add(item);
            OnChanged(item, CatalogChangeKind.Added, item.Quantity);
            added++;
        }

        return added;
    }
    public async Task<int> ImportStreamAsync(
        ICatalogImporter importer,
        string path,
        IProgress<int>? progress = null,
        CancellationToken ct = default)
    {
        var added = 0;
        var totalProcessed = 0;

        await foreach (var item in importer.StreamAsync(path, ct))
        {
            ct.ThrowIfCancellationRequested();
            totalProcessed++;

            if (_store.GetById(item.Id) is null)
            {
                _store.Add(item);
                OnChanged(item, CatalogChangeKind.Added, item.Quantity);
                added++;
            }

            // Повідомляємо підписника про обробку чергового запису
            progress?.Report(totalProcessed);
        }

        return added;
    }
}
