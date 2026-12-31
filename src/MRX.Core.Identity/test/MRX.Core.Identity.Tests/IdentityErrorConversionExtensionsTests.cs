using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using MRX.Core.Common.Errors;
using MRX.Core.Common.ModelBinding;
using MRX.Core.Errors;

namespace MRX.Core.Identity.Tests;

public class IdentityErrorConversionExtensionsTests
{
    private static readonly IdentityError DuplicateEmail = new()
        { Code = "DuplicateEmail", Description = "The email is taken." };

    private static readonly IdentityError PasswordTooShort = new()
        { Code = "PasswordTooShort", Description = "The password is too short." };

    private static readonly CodedError[] Expected =
    [
        new("DuplicateEmail", "The email is taken."),
        new("PasswordTooShort", "The password is too short.")
    ];

    public static TheoryData<IEnumerable<IdentityError>> Sequences =>
    [
        new[] { DuplicateEmail, PasswordTooShort },
        new List<IdentityError> { DuplicateEmail, PasswordTooShort },
        new[] { DuplicateEmail, PasswordTooShort }.Where(_ => true)
    ];

    [Fact]
    public void Converts_a_single_error() => Assert.Equal(Expected[0], DuplicateEmail.ToCodedError());

    [Theory]
    [MemberData(nameof(Sequences))]
    public void Converts_any_sequence_in_order(IEnumerable<IdentityError> errors) =>
        Assert.Equal(Expected, errors.ToCodedErrors());

    [Fact]
    public void Converts_an_array() =>
        Assert.Equal(Expected, new[] { DuplicateEmail, PasswordTooShort }.ToCodedErrors());

    [Fact]
    public void Converts_a_failed_result() =>
        Assert.Equal(Expected, IdentityResult.Failed(DuplicateEmail, PasswordTooShort).ToCodedErrors());

    [Fact]
    public void A_successful_result_has_no_errors() => Assert.Empty(IdentityResult.Success.ToCodedErrors());

    [Fact]
    public void ThrowIfFailed_ignores_a_successful_result() => IdentityResult.Success.ThrowIfFailed();

    [Fact]
    public void Converted_errors_can_be_returned_from_a_controller()
    {
        using ServiceProvider services = new ServiceCollection().AddLogging().AddControllers().Services
            .BuildServiceProvider();
        TestController controller = new()
        {
            ControllerContext = new ControllerContext
                { HttpContext = new DefaultHttpContext { RequestServices = services } }
        };

        ObjectResult result = controller.CodedErrors(IdentityResult.Failed(DuplicateEmail, PasswordTooShort)
            .ToCodedErrors());

        ProblemDetails problem = Assert.IsType<ProblemDetails>(result.Value);
        Assert.Equal(400, result.StatusCode);
        Assert.Equal(ErrorTypes.InvalidRequest, problem.Type);
        Dictionary<string, CodedError[]> errors =
            Assert.IsType<Dictionary<string, CodedError[]>>(problem.Extensions["errors"]);
        Assert.Equal(Expected, Assert.Single(errors).Value);
        Assert.Equal("$", Assert.Single(errors).Key);
    }

    private class TestController : ControllerBase;

    [Fact]
    public async Task Thrown_errors_are_reported_by_the_exception_handler()
    {
        await using ServiceProvider services = new ServiceCollection().BuildServiceProvider();
        using MemoryStream body = new();
        DefaultHttpContext context = new() { RequestServices = services, Response = { Body = body } };
        CodedErrorsException exception = Assert.Throws<CodedErrorsException>(() =>
            IdentityResult.Failed(DuplicateEmail, PasswordTooShort).ThrowIfFailed());

        Assert.True(await new CodedErrorsExceptionHandler().TryHandleAsync(context, exception, default));

        using JsonDocument json = JsonDocument.Parse(body.ToArray());
        Assert.Equal(400, context.Response.StatusCode);
        Assert.Equal(ErrorTypes.InvalidRequest, json.RootElement.GetProperty("type").GetString());
        Assert.Equal(Expected, json.RootElement.GetProperty("errors").GetProperty("$")
            .Deserialize<CodedError[]>(JsonSerializerOptions.Web));
    }
}