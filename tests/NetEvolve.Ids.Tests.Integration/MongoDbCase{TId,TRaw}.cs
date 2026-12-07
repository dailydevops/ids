namespace NetEvolve.Ids.Tests.Integration;

using System.Linq.Expressions;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;

/// <summary>
/// An ID and its raw value in every shape: <c>_id</c>, property, list element, dictionary key and nullable. The dictionary has the
/// representation of an array of documents, which works for every key type; the default representation (a document) needs string keys.
/// </summary>
public sealed class MongoDbCase<TId, TRaw>(string name, TId id, TRaw raw) : MongoDbCase(name)
    where TId : struct
    where TRaw : notnull
{
    // Translating a query needs a client but no connection: the client connects in the background and never finishes.
    private static readonly Lazy<MongoClient> Offline = new(() =>
        new MongoClient("mongodb://localhost:1/?serverSelectionTimeoutMS=100")
    );

    public override (string Id, string Raw) Compare() => (Hex(Document(id)), Hex(Document(raw)));

    public override bool RoundTrips()
    {
        MongoDbConfiguration.Ensure();
        var document = Back(Document(id));
        var nullable = Back(new MongoDbNullableDocument<TId> { Value = id });
        var none = Back(new MongoDbNullableDocument<TId>());
        return IsDocumentOf(document, id) && nullable.Value.Equals(id) && none.Value is null;
    }

    public override (string Id, string Raw)[] Queries()
    {
        MongoDbConfiguration.Ensure();
        return [(Query(Equal(id)), Query(Equal(raw))), (Query(Contains(id)), Query(Contains(raw)))];
    }

    public override (string Id, string Raw) DictionaryAsDocument()
    {
        MongoDbConfiguration.Ensure();
        return (Outcome(id), Outcome(raw));

        static string Outcome<T>(T key)
            where T : notnull
        {
            try
            {
                return Hex(new MongoDbDocumentKeyDocument<T> { Map = { [key] = 1 } });
            }
            catch (BsonSerializationException exception)
            {
                return "BsonSerializationException: " + (exception.InnerException ?? exception).Message;
            }
        }
    }

    public override async Task<string?> VerifyAsync(IMongoDatabase database, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(database);
        MongoDbConfiguration.Ensure();

        var collectionName = "c_" + Guid.NewGuid().ToString("N");
        var collection = database.GetCollection<MongoDbDocument<TId>>(collectionName);
        await collection.InsertOneAsync(Document(id), cancellationToken: cancellationToken);

        var filter = Builders<MongoDbDocument<TId>>.Filter;
        var byLinq = await (
            (IAsyncCursorSource<MongoDbDocument<TId>>)collection.AsQueryable().Where(Equal(id))
        ).ToListAsync(cancellationToken);
        var byContains = await (
            (IAsyncCursorSource<MongoDbDocument<TId>>)collection.AsQueryable().Where(Contains(id))
        ).ToListAsync(cancellationToken);
        var byFilter = await FindAsync(collection, filter.Eq(d => d.Id, id), cancellationToken);
        var byIn = await FindAsync(collection, filter.In(d => d.Id, [id]), cancellationToken);
        var byElement = await FindAsync(collection, filter.AnyEq(d => d.Items, id), cancellationToken);
        var byOther = await FindAsync(collection, filter.Eq(d => d.Other, id), cancellationToken);
        using var storedCursor = await database
            .GetCollection<BsonDocument>(collectionName)
            .FindAsync(FilterDefinition<BsonDocument>.Empty, cancellationToken: cancellationToken);
        var stored = await storedCursor.SingleAsync(cancellationToken);

        if (byLinq.Count != 1 || byContains.Count != 1)
        {
            return $"LINQ found {byLinq.Count} and {byContains.Count} documents, expected 1.";
        }

        if (byFilter.Count != 1 || byIn.Count != 1 || byElement.Count != 1 || byOther.Count != 1)
        {
            return "A filter did not find exactly one document.";
        }

        if (!IsDocumentOf(byLinq[0], id))
        {
            return "The document read back differs from the stored one.";
        }

        var expected = Document(raw).ToBsonDocument();
        return stored == expected ? null : $"Stored {stored}, the raw value is stored as {expected}.";
    }

    private static async Task<List<MongoDbDocument<TId>>> FindAsync(
        IMongoCollection<MongoDbDocument<TId>> collection,
        FilterDefinition<MongoDbDocument<TId>> filter,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var cursor = await collection.FindAsync(filter, cancellationToken: cancellationToken);
        return await cursor.ToListAsync(cancellationToken);
    }

    private static MongoDbDocument<T> Document<T>(T value)
        where T : notnull =>
        new()
        {
            Id = value,
            Other = value,
            Items = [value, value],
            Map = { [value] = 1 },
        };

    private static bool IsDocumentOf<T>(MongoDbDocument<T> document, T value)
        where T : notnull =>
        document.Id.Equals(value)
        && document.Other.Equals(value)
        && document.Items.Count == 2
        && document.Items.All(item => item.Equals(value))
        && document.Map.Count == 1
        && document.Map[value] == 1;

    private static T Back<T>(T value) => BsonSerializer.Deserialize<T>(value.ToBson());

    private static string Hex<T>(T value) => Convert.ToHexString(value.ToBson());

    private static string Query<T>(Expression<Func<MongoDbDocument<T>, bool>> predicate)
        where T : notnull =>
        Offline
            .Value.GetDatabase("ids")
            .GetCollection<MongoDbDocument<T>>("c")
            .AsQueryable()
            .Where(predicate)
            .ToString()!;

    // The key sits in a field of a closure like a captured local; generic code cannot use the == of an ID in an expression.
    private static Expression<Func<MongoDbDocument<T>, bool>> Equal<T>(T value)
        where T : notnull
    {
        var parameter = Expression.Parameter(typeof(MongoDbDocument<T>), "d");
        var left = Expression.Property(parameter, nameof(MongoDbDocument<>.Id));
        return Expression.Lambda<Func<MongoDbDocument<T>, bool>>(Expression.Equal(left, Captured(value)), parameter);
    }

    private static Expression<Func<MongoDbDocument<T>, bool>> Contains<T>(T value)
        where T : notnull
    {
        var parameter = Expression.Parameter(typeof(MongoDbDocument<T>), "d");
        var left = Expression.Property(parameter, nameof(MongoDbDocument<>.Id));
        var list = Expression.Field(Expression.Constant(new Closure<List<T>> { Value = [value] }), "Value");
        return Expression.Lambda<Func<MongoDbDocument<T>, bool>>(
            Expression.Call(list, typeof(List<T>).GetMethod(nameof(List<>.Contains))!, left),
            parameter
        );
    }

    private static MemberExpression Captured<T>(T value) =>
        Expression.Field(Expression.Constant(new Closure<T> { Value = value }), nameof(Closure<>.Value));

    private sealed class Closure<T>
    {
        public T Value = default!;
    }
}
