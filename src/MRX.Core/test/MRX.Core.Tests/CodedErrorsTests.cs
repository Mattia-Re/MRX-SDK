using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using MRX.Core.Common.Errors;
using MRX.Core.Common.ModelBinding;

namespace MRX.Core.Tests;

public class CodedErrorsTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Defaults_to_bad_request_with_errors_under_root_key()
    {
        HttpResponseMessage res = await _client.GetAsync("/coded-errors/default");

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        ProblemDetails problem = (await res.Content.ReadFromJsonAsync<ProblemDetails>())!;
        Assert.Equal("Bad Request", problem.Title);
        Assert.Equal(ErrorTypes.InvalidRequest, problem.Type);
        Assert.Equal(400, problem.Status);

        // Must be readable the same way the auto wiring client reads it
        // (the server emits web-style camelCase members, so deserialize case-insensitively like the client does)
        JsonElement raw = (JsonElement)problem.Extensions["errors"]!;
        Dictionary<string, CodedError[]> errors =
            raw.Deserialize<Dictionary<string, CodedError[]>>(JsonSerializerOptions.Web)!;
        CodedError[] root = Assert.Single(errors).Value;
        Assert.Equal("$", errors.Keys.Single());
        Assert.Equal([new CodedError("A", "first"), new CodedError("B", "second")], root);
    }

    [Fact]
    public async Task Fill_ins_override_problem_defaults()
    {
        HttpResponseMessage res = await _client.GetAsync("/coded-errors/custom");

        Assert.Equal((HttpStatusCode)422, res.StatusCode);
        ProblemDetails problem = (await res.Content.ReadFromJsonAsync<ProblemDetails>())!;
        Assert.Equal("Custom title", problem.Title);
        Assert.Equal("/errors/custom", problem.Type);
        Assert.Equal("custom detail", problem.Detail);
        Assert.Equal(422, problem.Status);
    }

    [Theory]
    [InlineData("/coded-errors/enumerable", HttpStatusCode.BadRequest)]
    [InlineData("/coded-errors/enumerable-custom", HttpStatusCode.UnprocessableEntity)]
    public async Task Accepts_any_enumerable_of_errors(string url, HttpStatusCode expectedStatus)
    {
        HttpResponseMessage res = await _client.GetAsync(url);

        Assert.Equal(expectedStatus, res.StatusCode);
        ProblemDetails problem = (await res.Content.ReadFromJsonAsync<ProblemDetails>())!;
        JsonElement raw = (JsonElement)problem.Extensions["errors"]!;
        Dictionary<string, CodedError[]> errors =
            raw.Deserialize<Dictionary<string, CodedError[]>>(JsonSerializerOptions.Web)!;
        Assert.Equal([new CodedError("A", "first"), new CodedError("B", "second")], errors["$"]);
    }

    [Fact]
    public async Task Title_defaults_to_the_phrase_of_the_status_code()
    {
        HttpResponseMessage res = await _client.GetAsync("/coded-errors/enumerable-custom");
        ProblemDetails problem = (await res.Content.ReadFromJsonAsync<ProblemDetails>())!;

        Assert.Equal("Unprocessable Entity", problem.Title);
    }

    [Theory]
    [InlineData("/coded-errors/default", "false")]
    [InlineData("/coded-errors/disambiguate", "true")]
    public async Task Sets_disambiguated_header_required_by_auto_wiring(string url, string expected)
    {
        HttpResponseMessage res = await _client.GetAsync(url);

        Assert.Equal(expected, Assert.Single(res.Headers.GetValues("X-Disambiguated")));
    }

    [Fact]
    public async Task Keyed_overload_groups_errors_by_key()
    {
        HttpResponseMessage res = await _client.GetAsync("/coded-errors/keyed");

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        ProblemDetails problem = (await res.Content.ReadFromJsonAsync<ProblemDetails>())!;
        JsonElement raw = (JsonElement)problem.Extensions["errors"]!;
        Dictionary<string, CodedError[]> errors =
            raw.Deserialize<Dictionary<string, CodedError[]>>(JsonSerializerOptions.Web)!;

        // Keys are normalized with the casing configured in the SDK options (SnakeCaseUpper in the test host)
        Assert.Equal(["NAME", "AGE"], errors.Keys);
        Assert.Equal([new CodedError("A", "first"), new CodedError("B", "second")], errors["NAME"]);
        Assert.Equal([new CodedError("C", "third")], errors["AGE"]);
    }

    [Fact]
    public async Task Keyed_overload_accepts_fill_ins()
    {
        HttpResponseMessage res = await _client.GetAsync("/coded-errors/keyed-custom");

        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
        ProblemDetails problem = (await res.Content.ReadFromJsonAsync<ProblemDetails>())!;
        Assert.Equal("Keyed title", problem.Title);
        Assert.Equal(ErrorTypes.InvalidRequest, problem.Type);
        Assert.Contains("NAME", ((JsonElement)problem.Extensions["errors"]!).EnumerateObject().Select(p => p.Name));
    }
}