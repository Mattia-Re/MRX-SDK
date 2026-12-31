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
