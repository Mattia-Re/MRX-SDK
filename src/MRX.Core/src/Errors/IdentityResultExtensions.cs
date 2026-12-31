using Microsoft.AspNetCore.Identity;
using MRX.Core.Common.Errors;
using MRX.Core.Common.ModelBinding;

namespace MRX.Core.Errors;

/// <summary>
///     Provides <see cref="IdentityResult" /> extensions for failing a request with ASP.NET Core Identity errors.
/// </summary>
public static class IdentityResultExtensions
{
    extension(IdentityResult result)
    {
        /// <summary>Throws the errors of a failed result under the root (<c>$</c>) key. Does nothing if it succeeded.</summary>
        /// <exception cref="CodedErrorsException">The result failed.</exception>
        public void ThrowIfFailed()
        {
            if (!result.Succeeded)
                throw new CodedErrorsException(result.Errors.Select(e => new CodedError(e.Code, e.Description)));
        }
    }
}
