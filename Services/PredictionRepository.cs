using Microsoft.Extensions.Options;
using MongoDB.Driver;
using OrangeMlApi.Config;
using OrangeMlApi.Models;

namespace OrangeMlApi.Services;

public class PredictionRepository
{
    private readonly IMongoCollection<PredictionResult> _collection;

    public PredictionRepository(IOptions<MongoSettings> options)
    {
        var settings = options.Value;
        var client = new MongoClient(settings.ConnectionString);
        var db = client.GetDatabase(settings.Database);
        _collection = db.GetCollection<PredictionResult>(settings.PredictionsCollection);
    }

    public Task InsertAsync(PredictionResult prediction) =>
        _collection.InsertOneAsync(prediction);

    public Task<List<PredictionResult>> GetLatestAsync(int limit = 50) =>
        _collection.Find(_ => true)
                   .SortByDescending(p => p.CreatedAt)
                   .Limit(limit)
                   .ToListAsync();
}
