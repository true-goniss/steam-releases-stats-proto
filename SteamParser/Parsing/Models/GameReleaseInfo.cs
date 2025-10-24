using System;

public class GameReleaseInfo
{
    public string AppId { get; set; }
    public string Name { get; set; }
    public string ReleaseDateStr { get; set; }
    
    public DateTime? ReleaseDate { get; set; } 

    public int Followers { get; set; }

    public override string ToString()
    {
        return $"AppID: {AppId}, Name: {Name}, Release: {ReleaseDateStr}, Followers: {Followers}";
    }
}