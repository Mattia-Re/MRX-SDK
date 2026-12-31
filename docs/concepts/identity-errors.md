# Identity Errors

## What it is

ASP.NET Core Identity reports failures such as `DuplicateEmail` or `PasswordTooShort` as
[`IdentityError`](https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.identity.identityerror)
instances, which carry a code but no field. The server returns them as they are, and the client
decides which field each code belongs to.

## Server

Install the package. It doesn't need the ASP.NET Core shared framework, so an application layer can use it
too:

```
dotnet add package MRX.Core.Identity
```

`ThrowIfFailed` throws the errors of a failed `IdentityResult`, and does nothing if it succeeded:

```csharp
using MRX.Core.Identity;

IdentityResult result = await userManager.CreateAsync(user, command.Password);
result.ThrowIfFailed();
```

With the exception handler from [Throwing Coded Errors](throwing-coded-errors.md#setup), the response is a
**400** `ProblemDetails` that lists the errors under the root key:

```json
{
  "type": "/errors/invalid-request",
  "title": "Bad Request",
  "status": 400,
  "detail": "One or more errors occurred",
  "errors": {
    "$": [{ "code": "DuplicateEmail", "description": "Email 'a@b.com' is already taken." }]
  }
}
```

### Converting errors

To do something else with the errors, convert them to
[`CodedError`](xref:MRX.Core.Common.ModelBinding.CodedError):

```csharp
CodedError one = identityError.ToCodedError();
CodedError[] many = identityErrors.ToCodedErrors(); // any IEnumerable<IdentityError>
CodedError[] failed = identityResult.ToCodedErrors(); // empty if the result succeeded
```

For example, throw them with another status code, or return them from a controller with
[`CodedErrors`](returning-coded-errors.md):

```csharp
throw new CodedErrorsException(409, result.ToCodedErrors());

return this.CodedErrors(result.ToCodedErrors());
```

## Client

Mark the properties that should receive an error with
[`ErrorCode`](xref:MRX.UI.ErrorsAutoWiring.Wiring.ErrorCodeAttribute), and the classes that
declare them with [`Scanned`](xref:MRX.Reflection.Attributes.ScannedAttribute):

```csharp
[Scanned]
public class RegisterRequest
{
    [ErrorCode("DuplicateEmail")]
    [ErrorCode("InvalidEmail")]
    public string Email { get; set; } = "";

    [ErrorCode("PasswordTooShort")]
    [ErrorCode("PasswordRequiresDigit")]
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
    [ErrorCode("PasswordTooShort")]
    public string Password { get; set; } = "";
}
```

> [!IMPORTANT]
> A claim is ignored, and its error goes to `RootError`, if the class is not marked `[Scanned]`, or
> if the property sits inside a collection. An `[ErrorCode]` placed on a nested object property is
> also ignored: put it on a property inside that object. Only classes can be scanned, not structs.

Any other `$` error is also placed by code, so `[ErrorCode]` can claim your own codes too.

Identity error responses don't need the `X-Disambiguated` header, because the root key never carries a
binding source prefix.
