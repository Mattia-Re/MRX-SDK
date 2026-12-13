using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MRX.Core.Errors;

/// <summary>
///     Provides <see cref="ControllerBase" /> extensions for returning ASP.NET Core Identity errors.
/// </summary>
public static class IdentityErrorsExtensions
{
    extension(ControllerBase controller)
    {
        /// <summary>
        ///     Returns a "Bad request" identity errors response carrying <paramref name="error" /> under the root
        ///     (<c>$</c>) key.
        /// </summary>
        /// <param name="error">The identity error to return.</param>
        public IActionResult IdentityErrors(IdentityError error)
            => controller.IdentityErrors([error]);

        /// <summary>
        ///     Returns a "Bad request" identity errors response carrying <paramref name="errors" /> under the root
        ///     (<c>$</c>) key.
        /// </summary>
        /// <param name="errors">The identity errors to return.</param>
        public IActionResult IdentityErrors(IEnumerable<IdentityError> errors)
            => new IdentityErrorsResult([.. errors]);

        /// <summary>
        ///     Returns a "Bad request" identity errors response carrying the errors of a failed
        ///     <paramref name="result" /> under the root (<c>$</c>) key.
        /// </summary>
        /// <param name="result">The failed identity result.</param>
        /// <exception cref="ArgumentException"><paramref name="result" /> succeeded.</exception>
        public IActionResult IdentityErrors(IdentityResult result)
        {
            if (result.Succeeded)
                throw new ArgumentException("A successful IdentityResult has no errors to return.", nameof(result));

            return controller.IdentityErrors(result.Errors);
        }
    }
}
