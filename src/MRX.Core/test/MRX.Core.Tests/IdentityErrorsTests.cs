using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using MRX.Core.Common.Errors;
using MRX.Core.Errors;
using MRX.Core.TestHost.Controllers;

namespace MRX.Core.Tests;

public class IdentityErrorsTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory.CreateClient();
    
    [Fact]
    public void IdentityErrors_returns_identity_errors_result()
    {
        IdentityErrorsController sut = new();
        IActionResult result = sut.IdentityErrors(new IdentityError
            { Code = "TestErrorCode", Description = "TestErrorDescription" });

        Assert.IsType<IdentityErrorsResult>(result);
    }

    [Fact]
    public async Task IdentityErrors_responds_with_mrx_format()
    {
        HttpResponseMessage res = await _client.GetAsync("/identity-errors");
        JsonElement json = (await JsonDocument.ParseAsync(await res.Content.ReadAsStreamAsync())).RootElement;
        
        Assert.Equal(JsonValueKind.Object, json.ValueKind);
        Assert.True(json.TryGetProperty("errors", out JsonElement errors));
        Assert.Equal(JsonValueKind.Object, errors.ValueKind);
        Assert.True(errors.TryGetProperty("$", out JsonElement root));
        Assert.Equal(JsonValueKind.Array, root.ValueKind);

        // Check to ensure that the subsequent foreach loop runs
        Assert.True(root.GetArrayLength() > 0);
        
        foreach (JsonElement err in root.EnumerateArray())
        {
            Assert.Equal(JsonValueKind.Object, err.ValueKind);
            Assert.True(err.TryGetProperty("code", out JsonElement _));
            Assert.True(err.TryGetProperty("description", out JsonElement _));
        }
    }

    [Fact]
    public async Task IdentityErrors_problem_type_is_identity_errors()
    {
        HttpResponseMessage res = await _client.GetAsync("identity-errors");
        JsonElement json = (await JsonDocument.ParseAsync(await res.Content.ReadAsStreamAsync())).RootElement;
        
        Assert.Equal(JsonValueKind.Object, json.ValueKind);
        Assert.True(json.TryGetProperty("type", out JsonElement type));
        Assert.Equal(JsonValueKind.String, type.ValueKind);
        Assert.Equal(ErrorTypes.IdentityErrors, type.GetString());
    }

    [Theory]
    [InlineData("/identity-errors", new[] { "TestErrorCode" })]
    [InlineData("/identity-errors/many", new[] { "DuplicateEmail", "PasswordTooShort" })]
    [InlineData("/identity-errors/result", new[] { "DuplicateEmail", "PasswordTooShort" })]
    public async Task IdentityErrors_responds_with_the_code_of_each_error(string url, string[] codes)
    {
        HttpResponseMessage res = await _client.GetAsync(url);
        JsonElement json = (await JsonDocument.ParseAsync(await res.Content.ReadAsStreamAsync())).RootElement;

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal(ErrorTypes.IdentityErrors, json.GetProperty("type").GetString());
        Assert.Equal(codes,
            json.GetProperty("errors").GetProperty("$").EnumerateArray().Select(e => e.GetProperty("code").GetString()));
    }

    [Fact]
    public void IdentityErrors_rejects_a_successful_result()
    {
        IdentityErrorsController sut = new();

        Assert.Throws<ArgumentException>(() => sut.IdentityErrors(IdentityResult.Success));
    }

    [Fact]
    public async Task IdentityErrors_response_has_no_disambiguate_header()
    {
        HttpResponseMessage res = await _client.GetAsync("/identity-errors");
        
        Assert.False(res.Headers.TryGetValues("X-Disambiguated", out IEnumerable<string>? _));
    }
}