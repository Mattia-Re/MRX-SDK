# Error Mapping Factories

## What they are

An [`IErrorMappingFactory`](xref:MRX.UI.ErrorsAutoWiring.Abstractions.IErrorMappingFactory) decides
which form fields the errors of a response belong to.
[`ProblemDetailsHttpClient`](xref:MRX.UI.ErrorsAutoWiring.Http.ProblemDetailsHttpClient) picks one
based on the problem type:

| Problem type | Factory | Service key |
| --- | --- | --- |
| `/errors/identity-errors` | [`IdentityErrorsMappingFactory`](xref:MRX.UI.ErrorsAutoWiring.Wiring.IdentityErrorsMappingFactory) | `IdentityErrorsMappingFactoryKey` |
| Any other | [`DefaultErrorMappingFactory`](xref:MRX.UI.ErrorsAutoWiring.Wiring.DefaultErrorMappingFactory) | `ErrorsMappingFactoryKey` |

The keys are constants on
[`ErrorsAutoWiringDependencyInjectionConstants`](xref:MRX.UI.ErrorsAutoWiring.DependencyInjection.ErrorsAutoWiringDependencyInjectionConstants).

## Replacing a factory

Register your implementation as a keyed service under the key of the factory to replace:

```csharp
builder.Services.AddErrorsAutoWiringServices();

builder.Services.AddKeyedTransient<IErrorMappingFactory, MyErrorMappingFactory>(
    ErrorsAutoWiringDependencyInjectionConstants.ErrorsMappingFactoryKey);
```

`CreateErrorFieldMap` receives the `EditContext`, the errors by key, and whether those keys are
[disambiguated](disambiguation.md). It returns the errors of each `FieldIdentifier`.

What happens to [root-level errors](root-level-errors.md) depends on the factory being replaced. For
coded errors the client adds the `$` errors to `RootError` itself. For identity errors it leaves them
all to the factory, including the ones that belong on `RootError`.

## Upgrading from 1.0.0-rc5

- The factories are registered as keyed services. A factory registered without a key is no longer
  used.
- The third parameter of `CreateErrorFieldMap` is now `bool disambiguated`, instead of the
  `HttpResponseMessage`. The client reads the `X-Disambiguated` header itself.
