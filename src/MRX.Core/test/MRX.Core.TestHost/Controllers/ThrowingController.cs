using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MRX.Core.Common.Errors;
using MRX.Core.Common.ModelBinding;
using MRX.Core.Errors;
using MRX.Core.ModelBinding.Attributes;

namespace MRX.Core.TestHost.Controllers;

[ApiController]
public class ThrowingController : ControllerBase
{
    [HttpGet("/throw/mixed")]
    public IActionResult Mixed() => throw new CodedErrorsException(
        ("$", new CodedError("DuplicateEmail", "The email is taken.")),
        ("firstName", new CodedError("TooShort", "Too short.")));

    [HttpGet("/throw/disambiguate")]
    [Disambiguate]
    public IActionResult Disambiguated() =>
        throw new CodedErrorsException(("Body.name", new CodedError("TooShort", "Too short.")));

    [HttpGet("/throw/derived")]
    public IActionResult Derived() => throw new OutOfStockException();

    [HttpGet("/throw/identity")]
    public IActionResult Identity()
    {
        IdentityResult.Success.ThrowIfFailed();
        IdentityResult.Failed(new IdentityError { Code = "DuplicateEmail", Description = "The email is taken." })
            .ThrowIfFailed();
        return NoContent();
    }

    [HttpGet("/throw/app-coded")]
    public IActionResult AppCoded() => throw new TimeoutException();

    [HttpGet("/throw/app-other")]
    public IActionResult AppOther() => throw new NotSupportedException();

    private class OutOfStockException : CodedErrorsException
    {
        public OutOfStockException() : base(new CodedError("OutOfStock", "The item is out of stock."))
        {
            Type = "/errors/out-of-stock";
            StatusCode = 409;
            Title = "Conflict";
        }
    }
}
