using Microsoft.AspNetCore.Mvc;
using MRX.Core.Common.ModelBinding;
using MRX.Core.Errors;
using MRX.Core.ModelBinding.Attributes;

namespace MRX.Core.TestHost.Controllers;

[ApiController]
public class CodedErrorsController : ControllerBase
{
    [HttpGet("/coded-errors/default")]
    public IActionResult Default() =>
        this.CodedErrors(new CodedError("A", "first"), new CodedError("B", "second"));

    [HttpGet("/coded-errors/custom")]
    public IActionResult Custom() =>
        this.CodedErrors([new CodedError("A", "first")], "/errors/custom", 422, "custom detail", "Custom title");

    [HttpGet("/coded-errors/keyed")]
    public IActionResult Keyed() =>
        this.CodedErrors(("name", new CodedError("A", "first")), ("name", new CodedError("B", "second")),
            ("age", new CodedError("C", "third")));

    [HttpGet("/coded-errors/keyed-custom")]
    public IActionResult KeyedCustom() =>
        this.CodedErrors([("name", new CodedError("A", "first"))], type: null, title: "Keyed title", statusCode: 409);

    [HttpGet("/coded-errors/disambiguate")]
    [Disambiguate]
    public IActionResult Disambiguated() => this.CodedErrors(new CodedError("A", "first"));
}