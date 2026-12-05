namespace NetEvolve.Ids.Tests.Integration;

using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

public class MinimalApiBindingTests
{
    [Test]
    [Arguments("/int/42", HttpStatusCode.OK, "42")]
    [Arguments("/int?id=42", HttpStatusCode.OK, "42")]
    [Arguments("/int/not-a-number", HttpStatusCode.BadRequest, null)]
    [Arguments("/int?id=not-a-number", HttpStatusCode.BadRequest, null)]
    [Arguments("/guid/7f9619ff-8b86-d011-b42d-00c04fc964ff", HttpStatusCode.OK, "7f9619ff-8b86-d011-b42d-00c04fc964ff")]
    [Arguments(
        "/guid?id=7f9619ff-8b86-d011-b42d-00c04fc964ff",
        HttpStatusCode.OK,
        "7f9619ff-8b86-d011-b42d-00c04fc964ff"
    )]
    [Arguments("/guid/not-a-guid", HttpStatusCode.BadRequest, null)]
    [Arguments("/guid?id=not-a-guid", HttpStatusCode.BadRequest, null)]
    public async Task Id_BindsFromRouteAndQuery(
        string path,
        HttpStatusCode expectedStatus,
        string? expectedBody,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var builder = WebApplication.CreateSlimBuilder();
        _ = builder.WebHost.UseUrls("http://127.0.0.1:0");
        await using var app = builder.Build();
        _ = app.MapGet("/int/{id}", (IntBoundId id) => id.ToString());
        _ = app.MapGet("/int", (IntBoundId id) => id.ToString());
        _ = app.MapGet("/guid/{id}", (GuidBoundId id) => id.ToString());
        _ = app.MapGet("/guid", (GuidBoundId id) => id.ToString());
        await app.StartAsync(cancellationToken);
        try
        {
            using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
            using var response = await client.GetAsync(new Uri(path, UriKind.Relative), cancellationToken);

            _ = await Assert.That(response.StatusCode).IsEqualTo(expectedStatus);
            if (expectedBody is not null)
            {
                _ = await Assert
                    .That(await response.Content.ReadAsStringAsync(cancellationToken))
                    .IsEqualTo(expectedBody);
            }
        }
        finally
        {
            await app.StopAsync(cancellationToken);
        }
    }
}
