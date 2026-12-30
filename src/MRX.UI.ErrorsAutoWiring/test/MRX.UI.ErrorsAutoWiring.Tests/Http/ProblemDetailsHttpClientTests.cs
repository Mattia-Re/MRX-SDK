using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Options;
using Moq;
using Moq.Protected;
using MRX.Core.Common.Errors;
using MRX.Core.Common.ModelBinding;
using MRX.Reflection;
using MRX.Reflection.Attributes;
using MRX.Reflection.Caching;
using MRX.Core.TestHost.Controllers;
using MRX.Json.Abstractions;
using MRX.Json.Path;
using MRX.Json.Reflection.Abstractions;
using MRX.Json.Reflection.PropertyAccess;
using MRX.Parsing.Reflection;
using MRX.UI.ErrorsAutoWiring.Abstractions;
using MRX.UI.ErrorsAutoWiring.DependencyInjection;
using MRX.UI.ErrorsAutoWiring.Http;
using MRX.UI.ErrorsAutoWiring.ModelDiscovery;
using MRX.UI.ErrorsAutoWiring.Wiring;

namespace MRX.UI.ErrorsAutoWiring.Tests.Http;

public class ProblemDetailsHttpClientTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ProblemDetailsHttpClient_WiresErrorsCorrectly(bool disambiguated)
    {
        // Arrange

        var problem = new
        {
            type = "about:blank",
            status = 400,
            title = "Validation failed",
            detail = "One or more fields were invalid",
            errors = new Dictionary<string, CodedError[]>
            {
                { "$", [new CodedError("InvalidValue", "Resource is immutable")] },
                {
                    ResolveKeyFormat("id", "body", disambiguated),
                    [new CodedError("InvalidValue", "This value is not accepted")]
                }
            }
        };

        ProblemDetailsHttpClient client = CreateSut(problem, disambiguated);
        DataBindingSources sources = new()
        {
            Body = new ModelBindingTestFixtureController.MyRequest(
                100,
                new ModelBindingTestFixtureController.MyObject(200))
        };
        EditContext editContext = new(sources);

        HttpRequestMessage req = new(HttpMethod.Post, "/no-disambiguate")
        {
            Content = JsonContent.Create(sources.Body)
        };

        //Act

        await client.SendContextAwareAsync(editContext, req, CancellationToken.None);
        IEnumerable<string> messages = editContext.GetValidationMessages();

        // Assert

        Assert.Equal(2, messages.Count());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("true", "false")]
    [InlineData("maybe")]
    public async Task SendContextAwareAsync_Throws_WhenDisambiguatedHeaderIsMissingOrInvalid(params string[]? headerValues)
    {
        // Arrange
        var problem = new
        {
            type = "about:blank",
            status = 400,
            title = "Validation failed",
            errors = new Dictionary<string, CodedError[]>
            {
                { "email", [new CodedError("InvalidValue", "This value is not accepted")] }
            }
        };

        ProblemDetailsHttpClient client = CreateSut(problem, true, headerValues: headerValues ?? []);
        EditContext editContext = new(new DataBindingSources());
        HttpRequestMessage req = new(HttpMethod.Post, "/no-disambiguate");

        // Act
        Func<Task> act = () => client.SendContextAwareAsync(editContext, req, CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<InvalidOperationException>(act);
    }

    [Fact]
    public async Task SendContextAwareAsync_MapsIdentityErrors_WithoutDisambiguatedHeader()
    {
        // Arrange
        var problem = new
        {
            type = ErrorTypes.IdentityErrors,
            status = 400,
            title = "Bad request",
            errors = new Dictionary<string, CodedError[]>
            {
                {
                    "$",
                    [
                        new CodedError("DuplicateEmail", "The email is duplicate."),
                        new CodedError("ConcurrencyFailure", "The user was modified.")
                    ]
                }
            }
        };

        ProblemDetailsHttpClient client = CreateSut(problem, false, headerValues: []);
        IdentityModel model = new() { Email = "duplicate@example.com" };
        DataBindingSources sources = new() { Body = model };
        EditContext editContext = new(sources);
        HttpRequestMessage req = new(HttpMethod.Post, "/identity-errors");

        // Act
        await client.SendContextAwareAsync(editContext, req, CancellationToken.None);

        // Assert
        Assert.Equal(["The email is duplicate."],
            editContext.GetValidationMessages(FieldIdentifier.Create(() => model.Email)));
        Assert.Equal(["The user was modified."],
            editContext.GetValidationMessages(FieldIdentifier.Create(() => sources.RootError)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SendContextAwareAsync_MapsRootErrorsByCode_AndKeyedErrorsByPath(bool disambiguated)
    {
        // Arrange
        var problem = new
        {
            type = ErrorTypes.InvalidRequest,
            status = 400,
            title = "Bad request",
            errors = new Dictionary<string, CodedError[]>
            {
                {
                    "$",
                    [
                        new CodedError("DuplicateEmail", "The email is duplicate."),
                        new CodedError("ConcurrencyFailure", "The user was modified.")
                    ]
                },
                {
                    ResolveKeyFormat("email", "body", disambiguated),
                    [new CodedError("InvalidValue", "This value is not accepted")]
                }
            }
        };

        ProblemDetailsHttpClient client = CreateSut(problem, disambiguated);
        IdentityModel model = new() { Email = "duplicate@example.com" };
        DataBindingSources sources = new() { Body = model };
        EditContext editContext = new(sources);
        HttpRequestMessage req = new(HttpMethod.Post, "/mixed-errors");

        // Act
        await client.SendContextAwareAsync(editContext, req, CancellationToken.None);

        // Assert
        Assert.Equal(["The email is duplicate.", "This value is not accepted"],
            editContext.GetValidationMessages(FieldIdentifier.Create(() => model.Email)));
        Assert.Equal(["The user was modified."],
            editContext.GetValidationMessages(FieldIdentifier.Create(() => sources.RootError)));
    }

    [Scanned]
    private class IdentityModel
    {
        [Scanned, IdentityCode("DuplicateEmail")]
        public string Email { get; set; } = string.Empty;
    }

    private static ProblemDetailsHttpClient CreateSut(object? body, bool disambiguated,
        string contentType = "application/problem+json", string[]? headerValues = null)
    {
        Mock<HttpMessageHandler> mockHandler = new();
        mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(() =>
            {
                HttpResponseMessage res = new(HttpStatusCode.BadRequest);
                if (body != null)
                {
                    res.Content = new StringContent(
                        JsonSerializer.Serialize(body),
                        Encoding.UTF8,
                        contentType);
                }

                if (headerValues == null)
                    res.Headers.Add("X-Disambiguated", disambiguated.ToString());
                else if (headerValues.Length > 0)
                    res.Headers.TryAddWithoutValidation("X-Disambiguated", headerValues);

                return res;
            });

        HttpClient httpClient = new(mockHandler.Object)
        {
            BaseAddress = new Uri("https://localhost")
        };

        ProblemDetailsHttpClientOptions options = new();
        IJsonPathWalkerFactory walkerFactory = new JsonPathWalkerFactory();
        IModelPropertyAccessorProvider accessorProvider = new ModelPropertyAccessorProvider([
            new StringNodeAccessor(),
            new ArrayElementAccessor(),
            new CustomIndexerArrayAccessor(new NumericParser())
        ]);
        IModelKeyPathVisitor modelVisitor = new ModelKeyPathVisitor(walkerFactory, accessorProvider);
        IErrorMappingFactory errorMappingFactory = new DefaultErrorMappingFactory(modelVisitor);
        IErrorMappingFactory identityErrorMappingFactory =
            new IdentityErrorsMappingFactory(new TypeScannerFactory(new TypeCache()));

        new ProblemDetailsHttpClientOptionsSetup(errorMappingFactory, identityErrorMappingFactory).Configure(options);

        return new ProblemDetailsHttpClient(httpClient, Options.Create(options));
    }

    private static string ResolveKeyFormat(string key, string sourceName, bool disambiguated)
    {
        return disambiguated
            ? $"{sourceName}.{key}"
            : key;
    }
}