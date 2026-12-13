# MRX.UI.ErrorsAutoWiring

Automatically wires ASP.NET Core `ProblemDetails` validation errors from HTTP responses into
Blazor `EditContext`, for use in Blazor clients.

ASP.NET Core Identity errors are placed on the properties marked with `[IdentityCode]`, in classes marked with
`[Scanned]`.

```
dotnet add package MRX.UI.ErrorsAutoWiring
```

Part of the [MRX SDK](https://github.com/Mattia-Re/MRX-SDK).
