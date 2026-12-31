# Throwing Coded Errors

## What it is

[`CodedErrorsException`](xref:MRX.Core.Common.Errors.CodedErrorsException) lets code outside of a
controller, such as a CQRS handler, fail the request with coded errors. An exception handler turns it
into the same response as [`CodedErrors`](returning-coded-errors.md), so controllers don't have to
inspect results. It lives in `MRX.Core.Common`, which doesn't depend on ASP.NET Core.

## Setup

```csharp
using MRX.Core.DependencyInjection;

builder.Services.AddMrxExceptionHandler();

WebApplication app = builder.Build();

app.UseExceptionHandler();
```

## Throwing

```csharp
throw new CodedErrorsException(new CodedError("AlreadyShipped", "This order has already been shipped."));

throw new CodedErrorsException(
    ("$", new CodedError("DuplicateEmail", "The email is taken.")),
    ("address.street", new CodedError("Unknown", "Unknown street.")));
```

Pass a status code first to replace the default **400**:

```csharp
throw new CodedErrorsException(409, new CodedError("AlreadyShipped", "This order has already been shipped."));
```

Errors without a key go under `$`. Keys follow the same rules as the keyed `CodedErrors` overloads,
including the binding source prefix when the action uses [`[Disambiguate]`](disambiguation.md).

For ASP.NET Core Identity, `ThrowIfFailed` from the `MRX.Core.Identity` package throws the errors of a failed
`IdentityResult` (see [Identity Errors](identity-errors.md)):

```csharp
using MRX.Core.Identity;

IdentityResult result = await userManager.CreateAsync(user, command.Password);
result.ThrowIfFailed();
```

## One type per response

The response type is `/errors/invalid-request` with status **400** by default. The title follows the status
code, e.g. "Conflict" for 409, unless you set `Title`. The type belongs to the
exception, not to each error, so a response always has exactly one. Derive from the exception to
describe a different problem:

```csharp
public class OutOfStockException : CodedErrorsException
{
    public OutOfStockException() : base(409, new CodedError("OutOfStock", "The item is out of stock."))
    {
        Type = "/errors/out-of-stock";
    }
}
```

## Using it with your own exception handlers

`AddMrxExceptionHandler` registers a standard `IExceptionHandler` that only handles
`CodedErrorsException`. Handlers run in registration order until one handles the exception:

```csharp
builder.Services.AddMrxExceptionHandler();
builder.Services.AddExceptionHandler<TimeoutExceptionHandler>();
builder.Services.AddExceptionHandler<CatchAllExceptionHandler>();
```

> [!IMPORTANT]
> Register a handler that handles every exception last, or coded errors will never reach the MRX one.
> To treat some `CodedErrorsException` differently, register your handler before it.

Your handlers can report any other exception as coded errors with `WriteCodedErrorsAsync`:

```csharp
using MRX.Core.Errors;

public class TimeoutExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not TimeoutException) return false;

        await httpContext.WriteCodedErrorsAsync(
            new CodedErrorsException(503, new CodedError("Timeout", "Try again.")),
            cancellationToken);
        return true;
    }
}
```

Responses go through `IProblemDetailsService`, so `CustomizeProblemDetails` applies to them.
