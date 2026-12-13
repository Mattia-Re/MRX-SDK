using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MRX.Core.Common.Errors;
using MRX.Core.Common.ModelBinding;

namespace MRX.Core.Errors;

/// <summary>A "Bad request" problem details response of type <see cref="ErrorTypes.IdentityErrors"/>, listing identity errors under
/// the root (<c>$</c>) key.</summary>
public class IdentityErrorsResult : IActionResult
{
    private readonly CodedError[] _errors;

    /// <summary>Creates a result carrying a single identity error.</summary>
    public IdentityErrorsResult(IdentityError error)
    {
        _errors = [new CodedError(error.Code, error.Description)];
    }

    /// <summary>Creates a result carrying <paramref name="errors"/>.</summary>
    public IdentityErrorsResult(params IdentityError[] errors)
    {
        _errors = [.. errors.Select(e => new CodedError(e.Code, e.Description))];
    }

    /// <inheritdoc />
    public async Task ExecuteResultAsync(ActionContext context)
    {
        BadRequestObjectResult result = new(new ProblemDetails
        {
            Type = ErrorTypes.IdentityErrors,
            Status = 400,
            Title = "Bad request",
            Detail = "One or more errors occurred",
            Extensions = new Dictionary<string, object?>
            {
                {
                    "errors",
                    new Dictionary<string, CodedError[]>
                    {
                        { "$", _errors }
                    }
                }
            }
        });
        await result.ExecuteResultAsync(context);
    }
}