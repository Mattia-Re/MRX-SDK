using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using MRX.Reflection.Abstractions.Caching;
using MRX.Reflection.Caching;

namespace MRX.Reflection.DependencyInjection;

/// <summary>
/// Provides extension methods for registering the MRX reflection cache in an <see cref="IServiceCollection"/>.
/// </summary>
public static class CachingExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers a shared <see cref="TypeCache"/> singleton with the default options.
        /// </summary>
        public IServiceCollection AddMrxReflectionCache() => services.AddMrxReflectionCache(_ => { });

        /// <summary>
        /// Registers a shared <see cref="TypeCache"/> singleton.
        /// </summary>
        /// <param name="configure">
        /// A delegate configuring <see cref="TypeCacheOptions"/>. Set <see cref="TypeCacheOptions.Capacity"/> to
        /// <c>0</c> to disable eviction.
        /// </param>
        public IServiceCollection AddMrxReflectionCache(Action<TypeCacheOptions> configure)
        {
            services.AddOptions<TypeCacheOptions>()
                .Configure(configure)
                .Validate(o => o.Capacity >= 0, $"{nameof(TypeCacheOptions.Capacity)} must be 0 or greater.");

            // Explicit factory: TypeCache's optional-capacity constructor makes constructor selection ambiguous
            services.TryAddSingleton(typeof(ITypeCache),
                sp => new TypeCache(sp.GetRequiredService<IOptions<TypeCacheOptions>>()));
            return services;
        }
    }
}
