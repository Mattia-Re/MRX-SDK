using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using MRX.Core.Common.Errors;

namespace MRX.Core.Errors;

/// <summary>
///     Turns a <see cref="CodedErrorsException" /> into a coded errors response. Every other exception is left to the
///     next registered <see cref="IExceptionHandler" />.
/// </summary>
public class CodedErrorsExceptionHandler : IExceptionHandler
{
    /// <inheritdoc />
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not CodedErrorsException codedErrors)
            return false;

        await httpContext.WriteCodedErrorsAsync(codedErrors, cancellationToken);
        return true;
    }
}
