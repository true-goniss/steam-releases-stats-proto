static class GameReleaseInfoMgr {
    
    // это могло и грузить html со steamdb, но в этом случае буду парсить из файлов..
    public static List<GameReleaseInfo> GetSteamDbData(string cachePath, SteamDbInfoParser parser, int defaultYear)
    {
        List<GameReleaseInfo> result = new List<GameReleaseInfo>();

        for (int i = 2; i <= 52; i++)
        {
            string path = System.IO.Path.Combine(cachePath, i + ".html");
            string text = System.IO.File.ReadAllText(path);
            text = text.Replace("\n", Environment.NewLine);
            List<GameReleaseInfo> parseRes = parser.ParseGames(text, defaultYear);

            result.AddRange(parseRes);
        }

        return result;
    }
}