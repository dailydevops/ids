using NetEvolve.Ids;
using NetEvolve.Ids.Xample.Domain;

// The domain project references none of the integration libraries. This project does, and requests the integrations for the
// IDs of the domain project.

[assembly: IdSupportEntityFramework<ForeignOrderId>]
[assembly: IdSupportEntityFramework<ForeignCustomerId>]
[assembly: IdSupportEntityFramework<ForeignCodeId>]
[assembly: IdSupportEntityFramework<ForeignTraceId>]

[assembly: IdSupportSystemTextJson<ForeignOrderId>]
[assembly: IdSupportSystemTextJson<ForeignCustomerId>]
[assembly: IdSupportSystemTextJson<ForeignCodeId>]
[assembly: IdSupportSystemTextJson<ForeignTraceId>]

[assembly: IdSupportOpenApi<ForeignOrderId>]
[assembly: IdSupportOpenApi<ForeignCustomerId>]
[assembly: IdSupportOpenApi<ForeignCodeId>]
[assembly: IdSupportOpenApi<ForeignTraceId>]

[assembly: IdSupportNSwag<ForeignOrderId>]
[assembly: IdSupportNSwag<ForeignCustomerId>]
[assembly: IdSupportNSwag<ForeignCodeId>]
[assembly: IdSupportNSwag<ForeignTraceId>]

[assembly: IdSupportSwashbuckle<ForeignOrderId>]
[assembly: IdSupportSwashbuckle<ForeignCustomerId>]
[assembly: IdSupportSwashbuckle<ForeignCodeId>]
[assembly: IdSupportSwashbuckle<ForeignTraceId>]

[assembly: IdSupportDapper<ForeignOrderId>]
[assembly: IdSupportDapper<ForeignCustomerId>]
[assembly: IdSupportDapper<ForeignCodeId>]
[assembly: IdSupportDapper<ForeignTraceId>]

[assembly: IdSupportMessagePack<ForeignOrderId>]
[assembly: IdSupportMessagePack<ForeignCustomerId>]
[assembly: IdSupportMessagePack<ForeignCodeId>]
[assembly: IdSupportMessagePack<ForeignTraceId>]

[assembly: IdSupportOrleans<ForeignOrderId>]
[assembly: IdSupportOrleans<ForeignCustomerId>]
[assembly: IdSupportOrleans<ForeignCodeId>]
[assembly: IdSupportOrleans<ForeignTraceId>]

[assembly: IdSupportSerilog<ForeignOrderId>]
[assembly: IdSupportSerilog<ForeignCustomerId>]
[assembly: IdSupportSerilog<ForeignCodeId>]
[assembly: IdSupportSerilog<ForeignTraceId>]

[assembly: IdSupportEntityFramework<ForeignNormalizedId>]
[assembly: IdSupportDapper<ForeignNormalizedId>]

[assembly: IdSupportEntityFramework<ForeignValidatedId>]
[assembly: IdSupportDapper<ForeignValidatedId>]
[assembly: IdSupportSystemTextJson<ForeignValidatedId>]
[assembly: IdSupportMessagePack<ForeignValidatedId>]
[assembly: IdSupportOrleans<ForeignValidatedId>]

[assembly: IdSupportEntityFramework<ForeignTryCreateId>]
[assembly: IdSupportDapper<ForeignTryCreateId>]
