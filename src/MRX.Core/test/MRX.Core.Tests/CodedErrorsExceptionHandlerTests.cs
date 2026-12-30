using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using MRX.Core.Common.Errors;
using MRX.Core.Common.ModelBinding;

namespace MRX.Core.Tests;

public class CodedErrorsExceptionHandlerTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Theory]
    [InlineData(null)]
    [InlineData("text/html")]
    public async Task Writes_root_and_keyed_errors(string? accept)
    {
        HttpRequestMessage req = new(HttpMethod.Get, "/throw/mixed");
        if (accept is not null) req.Headers.Add("Accept", accept);

        HttpResponseMessage res = await _client.SendAsync(req);
        (ProblemDetails problem, Dictionary<string, CodedError[]> errors) = await ReadAsync(res);

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal("application/problem+json", res.Content.Headers.ContentType?.MediaType);
        Assert.Equal(ErrorTypes.InvalidRequest, problem.Type);
        Assert.Equal([new CodedError("DuplicateEmail", "The email is taken.")], errors["$"]);
        // The test host uses SnakeCaseUpper keys
        Assert.Equal([new CodedError("TooShort", "Too short.")], errors["FIRST_NAME"]);
    }

    [Theory]
    [InlineData("/throw/mixed", "false")]
    [InlineData("/throw/disambiguate", "true")]
    public async Task Sets_disambiguated_header(string url, string expected)
    {
        HttpResponseMessage res = await _client.GetAsync(url);

        Assert.Equal(expected, Assert.Single(res.Headers.GetValues("X-Disambiguated")));
    }

    [Fact]
    public async Task Derived_exception_sets_the_problem_members()
    {
        HttpResponseMessage res = await _client.GetAsync("/throw/derived");
        (ProblemDetails problem, _) = await ReadAsync(res);

        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
        Assert.Equal("/errors/out-of-stock", problem.Type);
        Assert.Equal("Conflict", problem.Title);
    }

    [Fact]
    public async Task ThrowIfFailed_reports_identity_errors_under_root_key()
    {
        HttpResponseMessage res = await _client.GetAsync("/throw/identity");
        (ProblemDetails problem, Dictionary<string, CodedError[]> errors) = await ReadAsync(res);

        Assert.Equal(ErrorTypes.InvalidRequest, problem.Type);
        Assert.Equal([new CodedError("DuplicateEmail", "The email is taken.")], Assert.Single(errors).Value);
    }

    [Fact]
    public async Task App_handler_can_write_coded_errors()
    {
        HttpResponseMessage res = await _client.GetAsync("/throw/app-coded");
        (_, Dictionary<string, CodedError[]> errors) = await ReadAsync(res);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, res.StatusCode);
        Assert.Equal([new CodedError("Timeout", "Try again.")], errors["$"]);
    }

    [Fact]
    public async Task Other_exceptions_are_left_to_app_handlers()
    {
        HttpResponseMessage res = await _client.GetAsync("/throw/app-other");

        Assert.Equal(HttpStatusCode.InternalServerError, res.StatusCode);
        Assert.Equal("app catch-all", await res.Content.ReadAsStringAsync());
    }

    private static async Task<(ProblemDetails, Dictionary<string, CodedError[]>)> ReadAsync(HttpResponseMessage res)
    {
        ProblemDetails problem = (await res.Content.ReadFromJsonAsync<ProblemDetails>())!;
        JsonElement raw = (JsonElement)problem.Extensions["errors"]!;
        return (problem, raw.Deserialize<Dictionary<string, CodedError[]>>(JsonSerializerOptions.Web)!);
    }
}
