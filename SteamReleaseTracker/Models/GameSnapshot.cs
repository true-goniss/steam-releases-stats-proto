using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace SteamReleaseTracker.Models;

public class GameSnapshot
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [BsonElement("gameId")]
    public string GameId { get; set; } = string.Empty;

    [BsonElement("steamAppId")]
    public string SteamAppId { get; set; } = string.Empty;

    [BsonElement("snapshotDate")]
    public DateTime SnapshotDate { get; set; }

    [BsonElement("followersCount")]
    public int FollowersCount { get; set; }

    [BsonElement("releaseDate")]
    public DateTime ReleaseDate { get; set; }
}