using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using MRX.Core.Common.Errors;

namespace MRX.Core.Errors;

/// <summary>
///     Provides <see cref="HttpContext" /> extensions for writing MRX coded errors outside of controllers.
/// </summary>
public static class CodedErrorsHttpContextExtensions
{
    extension(HttpContext httpContext)
    {
        /// <summary>
        ///     Writes <paramref name="exception" /> as a problem details response in the shape expected by the auto
        ///     wiring client. Call it from your own <see cref="IExceptionHandler" /> to report any other exception as
        ///     coded errors.
        /// </summary>
        /// <remarks>
        ///     The response goes through <see cref="IProblemDetailsService" /> when it is registered, so
        ///     <see cref="ProblemDetailsOptions.CustomizeProblemDetails" /> applies.
        /// </remarks>
        /// <param name="exception">The coded errors to write.</param>
        /// <param name="cancellationToken">A token used to cancel the operation.</param>
        public async Task WriteCodedErrorsAsync(CodedErrorsException exception,
            CancellationToken cancellationToken = default)
        {
            // The exception handler middleware clears the endpoint from the context and keeps it in this feature
            Endpoint? endpoint = httpContext.Features.Get<IExceptionHandlerFeature>()?.Endpoint
                                 ?? httpContext.GetEndpoint();

            CodedErrorsFormat.AddDisambiguatedHeader(httpContext.Response, endpoint?.Metadata);
            httpContext.Response.StatusCode = exception.StatusCode;

            ProblemDetails problemDetails = new()
            {
                Type = exception.Type,
                Status = exception.StatusCode,
                Title = exception.Title ?? CodedErrorsFormat.DefaultTitle(exception.StatusCode),
                Detail = exception.Detail,
                Extensions =
                {
                    [CodedErrorsProtocol.ErrorsExtension] =
                        CodedErrorsFormat.NormalizeKeys(httpContext, exception.Errors)
                }
            };

            IProblemDetailsService? service = httpContext.RequestServices.GetService<IProblemDetailsService>();
            if (service is not null && await service.TryWriteAsync(new ProblemDetailsContext
                {
                    HttpContext = httpContext,
                    AdditionalMetadata = endpoint?.Metadata,
                    Exception = exception,
                    ProblemDetails = problemDetails
                }))
                return;

            // No writer accepted the request, e.g. because of its Accept header. An expected error must not turn into
            // an unhandled one, so write it anyway
            await httpContext.Response.WriteAsJsonAsync(problemDetails, options: null,
                contentType: "application/problem+json", cancellationToken);
        }
    }
}