using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using MRX.Core.Common.ModelBinding;

namespace MRX.Core.Tests;

public class ProblemDetailsExtensionsTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task Coded_errors_from_a_response_can_be_read()
    {
        HttpResponseMessage res = await factory.CreateClient().GetAsync("/coded-errors/default");
        ProblemDetails problem = (await res.Content.ReadFromJsonAsync<ProblemDetails>())!;

        Assert.True(problem.TryGetValue("errors", out Dictionary<string, CodedError[]>? errors));
        Assert.Equal([new CodedError("A", "first"), new CodedError("B", "second")], errors!["$"]);
    }
}