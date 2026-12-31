# MRX.UI.ErrorsAutoWiring

Automatically wires ASP.NET Core `ProblemDetails` validation errors from HTTP responses into
Blazor `EditContext`, for use in Blazor clients.

Root errors, including ASP.NET Core Identity ones, are placed on the properties marked with `[ErrorCode]`, in classes marked with
`[Scanned]`.

```
dotnet add package MRX.UI.ErrorsAutoWiring
```

Part of the [MRX SDK](https://github.com/Mattia-Re/MRX-SDK).
