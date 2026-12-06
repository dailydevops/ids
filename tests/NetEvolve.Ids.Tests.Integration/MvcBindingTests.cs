namespace NetEvolve.Ids.Tests.Integration;

using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

public class MvcBindingTests
{
    [Test]
    [Arguments("/mvc/int/42", HttpStatusCode.OK, "42")]
    [Arguments("/mvc/int?id=42", HttpStatusCode.OK, "42")]
    [Arguments("/mvc/int/not-a-number", HttpStatusCode.BadRequest, null)]
    [Arguments("/mvc/int?id=not-a-number", HttpStatusCode.BadRequest, null)]
    [Arguments(
        "/mvc/guid/7f9619ff-8b86-d011-b42d-00c04fc964ff",
        HttpStatusCode.OK,
        "7f9619ff-8b86-d011-b42d-00c04fc964ff"
    )]
    [Arguments(
        "/mvc/guid?id=7f9619ff-8b86-d011-b42d-00c04fc964ff",
        HttpStatusCode.OK,
        "7f9619ff-8b86-d011-b42d-00c04fc964ff"
    )]
    [Arguments("/mvc/guid/not-a-guid", HttpStatusCode.BadRequest, null)]
    [Arguments("/mvc/guid?id=not-a-guid", HttpStatusCode.BadRequest, null)]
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
        _ = builder.Services.AddControllers();
        await using var app = builder.Build();
        _ = app.MapControllers();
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

    [Test]
    public async Task Id_BindsFromConfiguration(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Order:Number"] = "42",
                    ["Order:Token"] = "7f9619ff-8b86-d011-b42d-00c04fc964ff",
                }
            )
            .Build();

        var options = configuration.GetSection("Order").Get<MvcOrderOptions>()!;

        _ = await Assert.That(options.Number).IsEqualTo(new MvcIntId(42));
        _ = await Assert.That(options.Token).IsEqualTo(new MvcGuidId(new Guid("7f9619ff-8b86-d011-b42d-00c04fc964ff")));
    }

    [Test]
    public async Task Id_InvalidConfigurationValue_FailsToBind(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Order:Number"] = "not-a-number" })
            .Build();

        _ = await Assert
            .That(() => configuration.GetSection("Order").Get<MvcOrderOptions>())
            .Throws<InvalidOperationException>();
    }
}
