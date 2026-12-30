using Microsoft.AspNetCore.Diagnostics;
using MRX.Core.Common.Errors;
using MRX.Core.Common.ModelBinding;
using MRX.Core.Errors;

namespace MRX.Core.TestHost;

/// <summary>An app handler that reports its own exception as coded errors.</summary>
public class TimeoutExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not TimeoutException) return false;

        await httpContext.WriteCodedErrorsAsync(
            new CodedErrorsException(new CodedError("Timeout", "Try again.")) { StatusCode = 503 }, cancellationToken);
        return true;
    }
}

/// <summary>An app handler that handles anything left in its own format.</summary>
public class CatchAllExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception,
        CancellationToken cancellationToken)
    {
        httpContext.Response.StatusCode = 500;
        await httpContext.Response.WriteAsync("app catch-all", cancellationToken);
        return true;
    }
}
