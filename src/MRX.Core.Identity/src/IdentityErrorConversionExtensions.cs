using Microsoft.AspNetCore.Identity;
using MRX.Core.Common.ModelBinding;

namespace MRX.Core.Identity;

/// <summary>
///     Provides extensions for converting ASP.NET Core Identity errors to <see cref="CodedError" />.
/// </summary>
public static class IdentityErrorConversionExtensions
{
    extension(IdentityError error)
    {
        /// <summary>Converts the error to a <see cref="CodedError" /> with the same code and description.</summary>
        public CodedError ToCodedError() => new(error.Code, error.Description);
    }

    extension(IEnumerable<IdentityError> errors)
    {
        /// <summary>Converts each error to a <see cref="CodedError" />, keeping the order.</summary>
        public CodedError[] ToCodedErrors() => [.. errors.Select(e => e.ToCodedError())];
    }

    extension(IdentityResult result)
    {
        /// <summary>Converts the errors of the result. The array is empty if the result succeeded.</summary>
        public CodedError[] ToCodedErrors() => result.Errors.ToCodedErrors();
    }
}