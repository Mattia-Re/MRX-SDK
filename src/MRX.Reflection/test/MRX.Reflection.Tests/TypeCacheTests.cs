using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MRX.Reflection.Abstractions;
using MRX.Reflection.Abstractions.Caching;
using MRX.Reflection.Caching;
using MRX.Reflection.DependencyInjection;

namespace MRX.Reflection.Tests;

public class TypeCacheTests
{
    private static PropertyInfo[] Props(Type t) => t.GetProperties();

    [Fact]
    public void GetOrAdd_computes_once_per_type()
    {
        TypeCache cache = new();
        int calls = 0;

        PropertyInfo[] first = cache.GetOrAdd(typeof(string), t => { calls++; return Props(t); });
        PropertyInfo[] second = cache.GetOrAdd(typeof(string), t => { calls++; return Props(t); });

        Assert.Equal(1, calls);
        Assert.Same(first, second);
    }

    [Fact]
    public void GetOrAdd_evicts_least_recently_used_type_when_full()
    {
        TypeCache cache = new(capacity: 2);

        cache.GetOrAdd(typeof(int), Props);
        cache.GetOrAdd(typeof(long), Props);
        cache.GetOrAdd(typeof(int), Props);   // touch int: long becomes least recently used
        cache.GetOrAdd(typeof(short), Props); // evicts long

        Assert.Equal(2, cache.Count);
        Assert.True(cache.Contains(typeof(int)));
        Assert.True(cache.Contains(typeof(short)));
        Assert.False(cache.Contains(typeof(long)));
    }

    [Fact]
    public void Capacity_zero_disables_eviction()
    {
        TypeCache cache = new(capacity: 0);
        Type[] types = [typeof(int), typeof(long), typeof(short), typeof(byte), typeof(string)];

        foreach (Type t in types) cache.GetOrAdd(t, Props);

        Assert.Equal(types.Length, cache.Count);
    }

    [Fact]
    public void Negative_capacity_throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new TypeCache(-1));
    }

    [Fact]
    public void Clear_removes_all_types()
    {
        TypeCache cache = new();
        cache.GetOrAdd(typeof(int), Props);

        cache.Clear();

        Assert.Equal(0, cache.Count);
    }

    [Fact]
    public void GetOrAdd_is_thread_safe_under_contention()
    {
        TypeCache cache = new(capacity: 3);
        Type[] types = [typeof(int), typeof(long), typeof(short), typeof(byte), typeof(string), typeof(Guid)];

        Parallel.For(0, 10_000, i => cache.GetOrAdd(types[i % types.Length], Props));

        Assert.Equal(3, cache.Count);
    }

    [Fact]
    public void AddMrxReflectionCache_registers_configured_singleton()
    {
        using ServiceProvider sp = new ServiceCollection()
            .AddMrxReflectionCache(o => o.Capacity = 0)
            .BuildServiceProvider();

        ITypeCache cache = sp.GetRequiredService<ITypeCache>();

        Assert.Same(cache, sp.GetRequiredService<ITypeCache>());
        Assert.Equal(0, cache.Capacity);
    }

    [Fact]
    public void AddMrxTypeScannerFactory_registers_the_cache_it_needs()
    {
        using ServiceProvider sp = new ServiceCollection().AddMrxTypeScannerFactory().BuildServiceProvider();

        Assert.NotNull(sp.GetRequiredService<ITypeScannerFactory>());
        Assert.Equal(TypeCacheOptions.DefaultCapacity, sp.GetRequiredService<ITypeCache>().Capacity);
    }

    [Fact]
    public void AddMrxTypeScannerFactory_called_twice_registers_a_single_factory()
    {
        ServiceCollection services = new();

        services.AddMrxTypeScannerFactory().AddMrxTypeScannerFactory();

        Assert.Single(services, d => d.ServiceType == typeof(ITypeScannerFactory));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AddMrxTypeScannerFactory_keeps_explicit_cache_configuration(bool configureFirst)
    {
        ServiceCollection services = new();

        if (configureFirst) services.AddMrxReflectionCache(o => o.Capacity = 5);
        services.AddMrxTypeScannerFactory();
        if (!configureFirst) services.AddMrxReflectionCache(o => o.Capacity = 5);

        using ServiceProvider sp = services.BuildServiceProvider();

        Assert.Equal(5, sp.GetRequiredService<ITypeCache>().Capacity);
    }

    [Fact]
    public void AddMrxReflectionCache_uses_default_capacity()
    {
        using ServiceProvider sp = new ServiceCollection().AddMrxReflectionCache().BuildServiceProvider();

        Assert.Equal(TypeCacheOptions.DefaultCapacity, sp.GetRequiredService<ITypeCache>().Capacity);
    }

    [Fact]
    public void AddMrxReflectionCache_rejects_negative_capacity()
    {
        using ServiceProvider sp = new ServiceCollection()
            .AddMrxReflectionCache(o => o.Capacity = -1)
            .BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() => sp.GetRequiredService<ITypeCache>());
    }
}
