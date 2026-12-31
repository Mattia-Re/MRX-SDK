# Error Mapping Factories

## What they are

An [`IErrorMappingFactory`](xref:MRX.UI.ErrorsAutoWiring.Abstractions.IErrorMappingFactory) decides
which form fields the errors of a response belong to.
[`ProblemDetailsHttpClient`](xref:MRX.UI.ErrorsAutoWiring.Http.ProblemDetailsHttpClient) picks one
for each error, based on its key:

| Error key | Factory | Service key |
| --- | --- | --- |
| `$` | [`RootErrorsMappingFactory`](xref:MRX.UI.ErrorsAutoWiring.Wiring.RootErrorsMappingFactory) | `RootErrorsMappingFactoryKey` |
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

All [root-level errors](root-level-errors.md) go to the root errors factory, including the ones that belong
on `RootError`. The default factory only receives the other keys.

## Upgrading from 1.0.0-rc6

- The factory is chosen by error key instead of problem type, so one response can mix both kinds of
  errors.
- `IdentityErrorsMappingFactory`, `IdentityErrorsMappingFactoryKey` and the `IdentityErrorMappingFactory` option
  are now `RootErrorsMappingFactory`, `RootErrorsMappingFactoryKey` and `RootErrorMappingFactory`.
- A replaced root errors factory now receives every `$` error, not only those of type
  `/errors/identity-errors`, and must place unclaimed ones on `RootError`.
- `[IdentityCode]` is now `[ErrorCode]`, and claims any `$` error with a matching code.
- The `X-Disambiguated` header is only required when the response has keyed errors.

## Upgrading from 1.0.0-rc5

- The factories are registered as keyed services. A factory registered without a key is no longer
  used.
- The third parameter of `CreateErrorFieldMap` is now `bool disambiguated`, instead of the
  `HttpResponseMessage`. The client reads the `X-Disambiguated` header itself.
