using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MRX.Core.Errors;

namespace MRX.Core.TestHost.Controllers;

public class IdentityErrorsController : ControllerBase
{
    [HttpGet("/identity-errors")]
    public IActionResult FailWithIdentityErrors()
    {
        return this.IdentityErrors(new IdentityError { Code = "TestErrorCode", Description = "TestErrorDescription" });
    }

    [HttpGet("/identity-errors/many")]
    public IActionResult FailWithManyIdentityErrors() => this.IdentityErrors(Errors());

    [HttpGet("/identity-errors/result")]
    public IActionResult FailWithIdentityResult() => this.IdentityErrors(IdentityResult.Failed([.. Errors()]));

    private static IEnumerable<IdentityError> Errors()
    {
        yield return new IdentityError { Code = "DuplicateEmail", Description = "The email is taken." };
        yield return new IdentityError { Code = "PasswordTooShort", Description = "The password is too short." };
    }
}