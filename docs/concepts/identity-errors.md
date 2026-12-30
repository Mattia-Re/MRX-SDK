# Identity Errors

## What it is

ASP.NET Core Identity reports failures such as `DuplicateEmail` or `PasswordTooShort` as
[`IdentityError`](https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.identity.identityerror)
instances, which carry a code but no field. The server returns them as they are, and the client
decides which field each code belongs to.

## Server

The `IdentityErrors` extension methods on `ControllerBase` accept a single `IdentityError`, a sequence
of them, or a failed `IdentityResult`:

```csharp
using MRX.Core.Errors;

[HttpPost("register")]
public async Task<IActionResult> Register(RegisterRequest request)
{
    IdentityResult result = await userManager.CreateAsync(new User(request.Email), request.Password);

    if (!result.Succeeded)
        return this.IdentityErrors(result);

    return NoContent();
}
```

The response is a **400** `ProblemDetails` with type `/errors/identity-errors`
([`ErrorTypes.IdentityErrors`](xref:MRX.Core.Common.Errors.ErrorTypes)). All errors are listed under
the root key:

```json
{
  "type": "/errors/identity-errors",
  "title": "Bad request",
  "status": 400,
  "detail": "One or more errors occurred",
  "errors": {
    "$": [{ "code": "DuplicateEmail", "description": "Email 'a@b.com' is already taken." }]
  }
}
```

Passing a successful `IdentityResult` throws an `ArgumentException`.

Outside of a controller, call `result.ThrowIfFailed()` instead: see
[Throwing Coded Errors](throwing-coded-errors.md). That response has type `/errors/invalid-request`. The
client places the errors the same way, because it looks at the `$` key and not at the type.

## Client

Mark the properties that should receive an error with
[`IdentityCode`](xref:MRX.UI.ErrorsAutoWiring.Wiring.IdentityCodeAttribute), and the classes that
declare them with [`Scanned`](xref:MRX.Reflection.Attributes.ScannedAttribute):

```csharp
[Scanned]
public class RegisterRequest
{
    [IdentityCode("DuplicateEmail")]
    [IdentityCode("InvalidEmail")]
    public string Email { get; set; } = "";

    [IdentityCode("PasswordTooShort")]
    [IdentityCode("PasswordRequiresDigit")]
    public string Password { get; set; } = "";
}
```

Then send the request with
[`ProblemDetailsHttpClient`](xref:MRX.UI.ErrorsAutoWiring.Http.ProblemDetailsHttpClient), registered by
`AddErrorsAutoWiringServices`, using an `EditContext` whose model is a `DataBindingSources`:

```csharp
DataBindingSources sources = new() { Body = registerRequest };
EditContext editContext = new(sources);

await client.SendContextAwareAsync(editContext, httpRequest, cancellationToken);
```

## How errors are placed

- All four binding sources (`Body`, `Query`, `Path` and `Header`) are searched.
- An error is shown on every property that claims its code.
- An error that no property claims is shown on `DataBindingSources.RootError`.
- The server's description is used as the message. The code is only used for the lookup.

## Nested objects

To reach a property of a nested object, mark the nested class and also the property that holds it:

```csharp
[Scanned]
public class RegisterRequest
{
    [Scanned]
    public Credentials Credentials { get; set; } = new();
}

[Scanned]
public class Credentials
{
    [IdentityCode("PasswordTooShort")]
    public string Password { get; set; } = "";
}
```

> [!IMPORTANT]
> A claim is ignored, and its error goes to `RootError`, if the class is not marked `[Scanned]`, or
> if the property sits inside a collection. An `[IdentityCode]` placed on a nested object property is
> also ignored: put it on a property inside that object. Only classes can be scanned, not structs.

Any other `$` error is also placed by code, so `[IdentityCode]` can claim your own codes too.

Identity error responses don't need the `X-Disambiguated` header, because the root key never carries a
binding source prefix.
