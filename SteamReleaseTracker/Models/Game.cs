using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace SteamReleaseTracker.Models;

public class Game
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [BsonElement("steamAppId")]
    public string SteamAppId { get; set; } = string.Empty;

    [BsonElement("name")]
    public string Name { get; set; } = string.Empty;

    [BsonElement("releaseDate")]
    public DateTime ReleaseDate { get; set; }

    [BsonElement("storeUrl")]
    public string StoreUrl { get; set; } = string.Empty;

    [BsonElement("imageUrl")]
    public string ImageUrl { get; set; } = string.Empty;

    [BsonElement("shortDescription")]
    public string ShortDescription { get; set; } = string.Empty;

    [BsonElement("followersCount")]
    public int FollowersCount { get; set; }

    [BsonElement("dataCollectedAt")]
    public DateTime DataCollectedAt { get; set; }

    [BsonElement("tags")]
    public List<string> Tags { get; set; } = new();

    [BsonElement("platforms")]
    public List<string> Platforms { get; set; } = new();

    [BsonElement("source")]
    public string Source { get; set; } = "unknown";
}