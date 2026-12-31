# MRX.Core.Identity

Converts ASP.NET Core Identity errors to MRX `CodedError` instances. It doesn't require the ASP.NET Core shared
framework, so any application layer can use it.

```csharp
using MRX.Core.Identity;

CodedError one = identityError.ToCodedError();
CodedError[] many = identityErrors.ToCodedErrors(); // any IEnumerable<IdentityError>
CodedError[] failed = identityResult.ToCodedErrors();

identityResult.ThrowIfFailed(); // throws a CodedErrorsException with the errors
throw new CodedErrorsException(409, failed); // or throw them yourself
```

`AddMrxExceptionHandler()` from `MRX.Core` turns the exception into a response. In a controller you can also return
`this.CodedErrors(failed)`.

```
dotnet add package MRX.Core.Identity
```

Part of the [MRX SDK](https://github.com/Mattia-Re/MRX-SDK).
