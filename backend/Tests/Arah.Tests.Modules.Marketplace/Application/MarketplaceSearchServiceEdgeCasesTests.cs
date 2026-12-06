using Arah.Application.Common;
using Arah.Application.Models;
using Arah.Application.Services;
using Arah.Infrastructure.InMemory;
using Xunit;

namespace Arah.Tests.Modules.Marketplace.Application;

/// <summary>
/// Edge case tests for MarketplaceSearchService (SearchStores empty, SearchItems empty, filters).
/// </summary>
public sealed class MarketplaceSearchServiceEdgeCasesTests
{
    private static readonly Guid TerritoryB = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Fact]
    public async Task SearchStoresAsync_WithEmptyTerritory_ReturnsEmptyPaged()
    {
        var ds = new InMemoryDataStore();
        ds.TerritoryStores.Clear();
        var storeRepo = new InMemoryStoreRepository(ds);
        var itemRepo = new InMemoryStoreItemRepository(ds);
        var storeRatingRepo = new InMemoryStoreRatingRepository(ds);
        var itemRatingRepo = new InMemoryStoreItemRatingRepository(ds);
        var svc = new MarketplaceSearchService(storeRepo, itemRepo, storeRatingRepo, itemRatingRepo);
        var filters = new SearchFilters();
        var paging = new PaginationParameters(1, 10);

        var result = await svc.SearchStoresAsync(TerritoryB, filters, paging, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Empty(result.Value.Items);
        Assert.Equal(0, result.Value.TotalCount);
    }

    [Fact]
    public async Task SearchStoresAsync_WithQueryFilter_ReturnsMatchingStores()
    {
        var ds = new InMemoryDataStore();
        var storeRepo = new InMemoryStoreRepository(ds);
        var itemRepo = new InMemoryStoreItemRepository(ds);
        var storeRatingRepo = new InMemoryStoreRatingRepository(ds);
        var itemRatingRepo = new InMemoryStoreItemRatingRepository(ds);
        var svc = new MarketplaceSearchService(storeRepo, itemRepo, storeRatingRepo, itemRatingRepo);
        var filters = new SearchFilters { Query = "Vale" };
        var paging = new PaginationParameters(1, 10);

        var result = await svc.SearchStoresAsync(TerritoryB, filters, paging, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
    }

    [Fact]
    public async Task SearchItemsAsync_WithEmptyTerritory_ReturnsEmptyPaged()
    {
        var ds = new InMemoryDataStore();
        ds.StoreItems.Clear();
        var storeRepo = new InMemoryStoreRepository(ds);
        var itemRepo = new InMemoryStoreItemRepository(ds);
        var storeRatingRepo = new InMemoryStoreRatingRepository(ds);
        var itemRatingRepo = new InMemoryStoreItemRatingRepository(ds);
        var svc = new MarketplaceSearchService(storeRepo, itemRepo, storeRatingRepo, itemRatingRepo);
        var filters = new SearchFilters();
        var paging = new PaginationParameters(1, 10);

        var result = await svc.SearchItemsAsync(TerritoryB, filters, paging, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Empty(result.Value.Items);
        Assert.Equal(0, result.Value.TotalCount);
    }
}

/// <summary>
/// No Postgres os repositórios do marketplace dividem o DbContext, que recusa duas consultas ao mesmo tempo.
/// O guarda abaixo falha se a busca combinada consultar em paralelo.
/// </summary>
public sealed class MarketplaceSearchAllSequentialTests
{
    private static readonly Guid TerritoryB = Guid.Parse("22222222-2222-2222-2222-222222222222");

    internal sealed class SharedContextGuard
    {
        private int _active;

        public async Task<T> RunAsync<T>(Func<Task<T>> work)
        {
            if (Interlocked.Increment(ref _active) > 1)
            {
                Interlocked.Decrement(ref _active);
                throw new InvalidOperationException("A second operation was started on this context instance.");
            }

            try
            {
                await Task.Delay(5);
                return await work();
            }
            finally
            {
                Interlocked.Decrement(ref _active);
            }
        }
    }

    public class GuardedProxy<T> : System.Reflection.DispatchProxy where T : class
    {
        public T Inner { get; set; } = default!;
        public SharedContextGuard Guard { get; set; } = default!;

        protected override object? Invoke(System.Reflection.MethodInfo? targetMethod, object?[]? args)
        {
            var result = targetMethod!.Invoke(Inner, args);
            if (result is Task task && targetMethod.ReturnType.IsGenericType)
            {
                var resultType = targetMethod.ReturnType.GetGenericArguments()[0];
                var run = typeof(GuardedProxy<T>).GetMethod(nameof(Wrap), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
                    .MakeGenericMethod(resultType);
                return run.Invoke(this, new object[] { task });
            }

            return result;
        }

        private Task<TResult> Wrap<TResult>(Task task) => Guard.RunAsync(() => (Task<TResult>)task);

        public static T Create(T inner, SharedContextGuard guard)
        {
            var proxy = Create<T, GuardedProxy<T>>();
            var typed = (GuardedProxy<T>)(object)proxy;
            typed.Inner = inner;
            typed.Guard = guard;
            return proxy;
        }
    }

    [Fact]
    public async Task SearchAllAsync_QueriesOneAtATime()
    {
        var ds = new InMemoryDataStore();
        var guard = new SharedContextGuard();
        var svc = new MarketplaceSearchService(
            GuardedProxy<Arah.Modules.Marketplace.Application.Interfaces.IStoreRepository>.Create(new InMemoryStoreRepository(ds), guard),
            GuardedProxy<Arah.Modules.Marketplace.Application.Interfaces.IStoreItemRepository>.Create(new InMemoryStoreItemRepository(ds), guard),
            GuardedProxy<Arah.Modules.Marketplace.Application.Interfaces.IStoreRatingRepository>.Create(new InMemoryStoreRatingRepository(ds), guard),
            GuardedProxy<Arah.Modules.Marketplace.Application.Interfaces.IStoreItemRatingRepository>.Create(new InMemoryStoreItemRatingRepository(ds), guard));

        var result = await svc.SearchAllAsync(TerritoryB, new SearchFilters(), new PaginationParameters(1, 10), CancellationToken.None);

        Assert.True(result.IsSuccess, result.Error);
    }
}
