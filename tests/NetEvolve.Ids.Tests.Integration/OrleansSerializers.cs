namespace NetEvolve.Ids.Tests.Integration;

using Microsoft.Extensions.DependencyInjection;
using Orleans.Serialization;
using Orleans.Serialization.Cloning;

/// <summary>
/// A plain Orleans serializer without a silo. It sets up no assembly by hand, so the generated IDs are only found through the
/// type manifest that the generator registers with the assembly.
/// </summary>
internal static class OrleansSerializers
{
    internal static ServiceProvider Create(Action<ISerializerBuilder>? configure = null)
    {
        var services = new ServiceCollection();
        _ = services.AddSerializer(builder => configure?.Invoke(builder));
        return services.BuildServiceProvider();
    }

    internal static byte[] Bytes<T>(IServiceProvider services, T value) =>
        services.GetRequiredService<Serializer<T>>().SerializeToArray(value);

    internal static T Back<T>(IServiceProvider services, T value) =>
        services.GetRequiredService<Serializer<T>>().Deserialize(Bytes(services, value))!;

    internal static T Copy<T>(IServiceProvider services, T value) =>
        services.GetRequiredService<DeepCopier<T>>().Copy(value)!;
}
