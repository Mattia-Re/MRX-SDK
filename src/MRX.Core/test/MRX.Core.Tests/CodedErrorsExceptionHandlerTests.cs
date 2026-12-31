using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using MRX.Core.Common.Errors;
using MRX.Core.Common.ModelBinding;
using MRX.Core.Errors;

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

    [Theory]
    [InlineData(409, null, "Conflict")]
    [InlineData(409, "Custom title", "Custom title")]
    [InlineData(599, null, null)] // no standard phrase
    public async Task Title_matches_the_status_code_unless_set(int statusCode, string? title, string? expected)
    {
        await using ServiceProvider services = new ServiceCollection().BuildServiceProvider();
        using MemoryStream body = new();
        DefaultHttpContext context = new() { RequestServices = services, Response = { Body = body } };

        await context.WriteCodedErrorsAsync(
            new CodedErrorsException(statusCode, new CodedError("A", "first")) { Title = title });

        using JsonDocument json = JsonDocument.Parse(body.ToArray());
        Assert.Equal(expected,
            json.RootElement.TryGetProperty("title", out JsonElement actual) ? actual.GetString() : null);
    }

    [Fact]
    public void Constructors_set_the_status_code_and_errors()
    {
        CodedError error = new("A", "first");
        CodedErrorsException[] exceptions =
        [
            new(409, error),
            new(409, new List<CodedError> { error }),
            new(409, ("$", error)),
            new(409, new Dictionary<string, CodedError[]> { ["$"] = [error] })
        ];

        Assert.All(exceptions, e =>
        {
            Assert.Equal(409, e.StatusCode);
            Assert.Equal([error], e.Errors["$"]);
        });
        Assert.Equal(400, new CodedErrorsException(error).StatusCode);

        CodedErrorsException keyed = new(409, ("address.street", error), ("$", error));
        Assert.Equal(["address.street", "$"], keyed.Errors.Keys);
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