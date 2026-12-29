# Returning Coded Errors From Controllers

## What it is

Model binding validation turns invalid input into [`CodedError`](xref:MRX.Core.Common.ModelBinding.CodedError)
instances automatically. Errors that only your own code can detect — a business rule, the state of a
resource — need the same response shape so that the client can handle them the same way.
The `CodedErrors` extension methods on `ControllerBase` return that shape from an action:

```csharp
[HttpPost("{id}/ship")]
public IActionResult Ship(int id)
{
    if (order.IsShipped)
        return this.CodedErrors(new CodedError("AlreadyShipped", "This order has already been shipped."));

    // ...
}
```

The result is a `ProblemDetails` response created through `ControllerBase.Problem`, with an `errors`
extension holding a `Dictionary<string, CodedError[]>` — the same structure produced by model binding
validation, which is what [`ProblemDetailsHttpClient`](xref:MRX.UI.ErrorsAutoWiring.Http.ProblemDetailsHttpClient)
reads on the client.

The extensions are in the `MRX.Core.Errors` namespace.

> [!NOTE]
> Upgrading from `MRX.Core` 1.1.0-rc3: `CodedErrors` moved from `MRX.Core.ControllerBaseExtensions` to
> [`MRX.Core.Errors.CodedErrorsExtensions`](xref:MRX.Core.Errors.CodedErrorsExtensions). Add
> `using MRX.Core.Errors;` where you call it.

## Overloads

| Overload | Errors are keyed under |
| --- | --- |
| `CodedErrors(params IEnumerable<CodedError> errors)` | `$` ([root-level](root-level-errors.md)) |
| `CodedErrors(IEnumerable<CodedError> errors, string? type, int? statusCode, string? detail, string? title)` | `$` |
| `CodedErrors(params (string Key, CodedError Error)[] errors)` | the given key of each error |
| `CodedErrors((string Key, CodedError Error)[] errors, string? type, int? statusCode, string? detail, string? title)` | the given key of each error |

Without fill-ins the response uses **400**, the title **"Bad request"**, the detail
**"One or more validation errors occured"**, and the default `type` of `Problem`.

### Overriding the defaults

Use the overloads that take the errors as a collection and `type`. `type` is required there (pass `null` to keep the
default) so these overloads never compete with the `params` ones; `statusCode`, `detail` and `title`
are optional:

```csharp
return this.CodedErrors(
    [new CodedError("OutOfStock", "The item is out of stock.")],
    type: null,
    statusCode: StatusCodes.Status409Conflict,
    title: "Conflict");
```

### Attaching errors to fields

The keyed overloads let you associate each error to a field. Errors sharing a key are grouped into one
array:

```csharp
return this.CodedErrors(
    ("name", new CodedError("TooShort", "Name is too short.")),
    ("name", new CodedError("Reserved", "This name is reserved.")),
    ("address.street", new CodedError("Unknown", "Unknown street.")));
```

Keys are [JSON paths](xref:MRX.Json.Path.JsonPathWalker) relative to the binding source, exactly as
those produced by model binding validation, and `$` can be used for a root-level error.

> [!IMPORTANT]
> When the action uses [`[Disambiguate]`](disambiguation.md), keys must carry the binding source
> prefix yourself (e.g. `Body.name`). `CodedErrors` does not add it.

## Auto wiring compatibility

- The `errors` extension is always a `Dictionary<string, CodedError[]>`, so even the non-keyed overloads
  produce `{ "$": [...] }` rather than a bare array. A bare array would not be recognized by the client.
- `ProblemDetailsHttpClient` requires the `X-Disambiguated` response header. It is normally set during
  model validation, which doesn't run for errors you raise yourself, so `CodedErrors` adds it when
  absent (`true` if the action has `[Disambiguate]`, `false` otherwise).
