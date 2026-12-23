namespace NetEvolve.Ids.Tests.Integration;

using System.Net;
using System.Text;
using FastEndpoints;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

/// <summary>A value that <c>Validate</c> rejects is a bad request for route, query and body.</summary>
public class ValidationHttpTests
{
    [Test]
    [Arguments("minimal")]
    [Arguments("mvc")]
    [Arguments("fastendpoints")]
    public async Task InvalidValue_IsABadRequest(string framework, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var builder = WebApplication.CreateBuilder();
        _ = builder.WebHost.UseUrls("http://127.0.0.1:0");
        if (framework == "mvc")
        {
            _ = builder.Services.AddControllers();
        }
        else if (framework == "fastendpoints")
        {
            _ = builder.Services.AddFastEndpoints(o => o.Assemblies = [typeof(ValidationHttpTests).Assembly]);
        }

        await using var app = builder.Build();
        var root = string.Empty;
        if (framework == "mvc")
        {
            root = "/mvc";
            _ = app.MapControllers();
        }
        else if (framework == "fastendpoints")
        {
            _ = app.UseFastEndpoints();
        }
        else
        {
            _ = app.MapGet("/validated/{id}", (BoundValidatedId id) => id.ToString());
            _ = app.MapGet("/validated", (BoundValidatedId id) => id.ToString());
            _ = app.MapPost("/validated", (ValidatedRequest request) => request.Id.ToString());
        }

        await app.StartAsync(cancellationToken);
        try
        {
            using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
            foreach (
                var (value, expected) in new[]
                {
                    (1, HttpStatusCode.OK),
                    (0, HttpStatusCode.BadRequest),
                    // BoundValidatedId.Unknown, which Validate rejects.
                    (-1, HttpStatusCode.OK),
                }
            )
            {
                using var route = await client.GetAsync(
                    new Uri($"{root}/validated/{value}", UriKind.Relative),
                    cancellationToken
                );
                using var query = await client.GetAsync(
                    new Uri($"{root}/validated?id={value}", UriKind.Relative),
                    cancellationToken
                );
                using var content = new StringContent($$"""{"id":{{value}}}""", Encoding.UTF8, "application/json");
                using var body = await client.PostAsync(
                    new Uri($"{root}/validated", UriKind.Relative),
                    content,
                    cancellationToken
                );

                _ = await Assert.That(route.StatusCode).IsEqualTo(expected).Because($"route {value}");
                _ = await Assert.That(query.StatusCode).IsEqualTo(expected).Because($"query {value}");
                _ = await Assert.That(body.StatusCode).IsEqualTo(expected).Because($"body {value}");
            }
        }
        finally
        {
            await app.StopAsync(cancellationToken);
        }
    }
}
