using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MRX.Core.Common.Errors;
using MRX.Core.Common.ModelBinding;

namespace MRX.Core.Errors;

/// <summary>
///     Provides <see cref="ControllerBase" /> extensions for returning MRX coded errors.
/// </summary>
public static class CodedErrorsExtensions
{
    private const int DefaultStatusCode = StatusCodes.Status400BadRequest;
    private const string DefaultDetail = CodedErrorsFormat.ValidationDetail;

    extension(ControllerBase controller)
    {
        /// <summary>
        ///     Returns a "Bad request" problem details response with default values, carrying
        ///     <paramref name="errors" /> as root-level (<c>$</c>) errors.
        /// </summary>
        /// <param name="errors">The coded errors to return.</param>
        /// <returns>The problem details <see cref="ObjectResult" />.</returns>
        public ObjectResult CodedErrors(params IEnumerable<CodedError> errors) =>
            controller.CodedErrors(CodedErrorsGrouping.UnderRoot(errors), null, DefaultStatusCode, DefaultDetail, null);

        /// <summary>
        ///     Returns a problem details response carrying <paramref name="errors" /> in the "errors"
        ///     extension, as root-level (<c>$</c>) errors, in the shape expected by the auto wiring client
        ///     (<c>Dictionary&lt;string, CodedError[]&gt;</c>). The "X-Disambiguated" header is set if absent.
        /// </summary>
        /// <param name="errors">The coded errors to return.</param>
        /// <param name="type">The problem type, or <see langword="null" /> for <see cref="ErrorTypes.InvalidRequest" />. Required so this overload never competes with the <c>params</c> one.</param>
        /// <param name="statusCode">The HTTP status code; defaults to 400.</param>
        /// <param name="detail">The problem detail; defaults to a generic validation message.</param>
        /// <param name="title">The problem title, or <see langword="null" /> for the standard phrase of the status code.</param>
        /// <returns>The problem details <see cref="ObjectResult" />.</returns>
        public ObjectResult CodedErrors(
            IEnumerable<CodedError> errors,
            string? type,
            int statusCode = DefaultStatusCode,
            string? detail = DefaultDetail,
            string? title = null) =>
            controller.CodedErrors(CodedErrorsGrouping.UnderRoot(errors), type, statusCode, detail, title);

        /// <summary>
        ///     Returns a "Bad request" problem details response with default values, where each error is associated
        ///     to the given key (e.g. a field path such as <c>name</c>, or <c>$</c> for the root).
        /// </summary>
        /// <param name="errors">The errors to return, each paired with its key. Errors sharing a key are grouped.</param>
        /// <returns>The problem details <see cref="ObjectResult" />.</returns>
        public ObjectResult CodedErrors(params (string Key, CodedError Error)[] errors) =>
            controller.CodedErrors(CodedErrorsGrouping.ByKey(errors), null, DefaultStatusCode, DefaultDetail, null);

        /// <summary>
        ///     Returns a problem details response where each error is associated to the given key. See
        ///     <see cref="CodedErrors(ControllerBase, IEnumerable{CodedError}, string, int, string, string)" /> for the other parameters.
        /// </summary>
        /// <param name="errors">The errors to return, each paired with its key. Errors sharing a key are grouped.</param>
        /// <param name="type">The problem type, or <see langword="null" /> for <see cref="ErrorTypes.InvalidRequest" />. Required so this overload never competes with the <c>params</c> one.</param>
        /// <param name="statusCode">The HTTP status code; defaults to 400.</param>
        /// <param name="detail">The problem detail; defaults to a generic validation message.</param>
        /// <param name="title">The problem title, or <see langword="null" /> for the standard phrase of the status code.</param>
        /// <returns>The problem details <see cref="ObjectResult" />.</returns>
        public ObjectResult CodedErrors(
            (string Key, CodedError Error)[] errors,
            string? type,
            int statusCode = DefaultStatusCode,
            string? detail = DefaultDetail,
            string? title = null) =>
            controller.CodedErrors(CodedErrorsGrouping.ByKey(errors), type, statusCode, detail, title);

        private ObjectResult CodedErrors(Dictionary<string, CodedError[]> errors, string? type, int statusCode,
            string? detail, string? title)
        {
            ObjectResult result = controller.Problem(detail, null, statusCode,
                title ?? CodedErrorsFormat.DefaultTitle(statusCode), type ?? ErrorTypes.InvalidRequest);

            if (result.Value is ProblemDetails problemDetails)
                problemDetails.Extensions[CodedErrorsProtocol.ErrorsExtension] =
                    CodedErrorsFormat.NormalizeKeys(controller.HttpContext, errors);

            CodedErrorsFormat.AddDisambiguatedHeader(controller.Response,
                controller.ControllerContext.ActionDescriptor?.EndpointMetadata);

            return result;
        }
    }
}