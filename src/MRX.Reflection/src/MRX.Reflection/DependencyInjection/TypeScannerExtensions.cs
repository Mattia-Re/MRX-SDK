using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MRX.Reflection.Abstractions;

namespace MRX.Reflection.DependencyInjection;

/// <summary>Provides extension methods for registering type scanning in an <see cref="Microsoft.Extensions.DependencyInjection.IServiceCollection"/>.</summary>
public static class TypeScannerExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>Registers <see cref="ITypeScannerFactory"/> and the reflection cache it depends on.</summary>
        /// <remarks>
        /// The cache is registered with its default options. To configure it, also call
        /// <see cref="CachingExtensions"/>'s <c>AddMrxReflectionCache</c>, before or after this method.
        /// </remarks>
        public IServiceCollection AddMrxTypeScannerFactory()
        {
            services.AddMrxReflectionCache();
            services.TryAddTransient<ITypeScannerFactory, TypeScannerFactory>();
            return services;
        }
    }
}