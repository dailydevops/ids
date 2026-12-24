namespace NetEvolve.Ids.Tests.Integration;

using ByteAether.Ulid;
using Refit;

public interface IRefitMultipartApi
{
    [Multipart]
    [Post("/items")]
    Task IntAsync(RefitIntId part, CancellationToken cancellationToken = default);

    [Multipart]
    [Post("/items")]
    Task LongAsync(RefitLongId part, CancellationToken cancellationToken = default);

    [Multipart]
    [Post("/items")]
    Task GuidAsync(RefitGuidId part, CancellationToken cancellationToken = default);

    [Multipart]
    [Post("/items")]
    Task UlidAsync(RefitUlidId part, CancellationToken cancellationToken = default);

    [Multipart]
    [Post("/items")]
    Task StringAsync(RefitStringId part, CancellationToken cancellationToken = default);

    [Multipart]
    [Post("/items")]
    Task DeclaredAsync(RefitDeclaredGuidId part, CancellationToken cancellationToken = default);

    [Multipart]
    [Post("/items")]
    Task RawGuidAsync(Guid part, CancellationToken cancellationToken = default);

    [Multipart]
    [Post("/items")]
    Task TextAsync(string part, CancellationToken cancellationToken = default);
}
