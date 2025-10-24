using System.Text;

using static Utils;

static class AppInfoMgr {

    public static async Task<bool> UpdateSteamInfo(
        SteamAppInfoParser steamAppInfoParser, 
        string cacheFolderPath, 
        string appid,
        CancellationToken cancellationToken = default)
    {
        (bool Success, string Content) = await Utils.getHttpPage(
            "https://store.steampowered.com/api/appdetails?appids=" + appid + "&cc=us&l=en",
            cancellationToken: cancellationToken); 

        if (Success)
        {
            try
            {
                SteamAppInfoResult result = steamAppInfoParser.ParseSingle(Content);
                bool success = true;
                SteamAppInfo info = result.AppInfo;
                string json = result.OriginalJson;

                bool res = CacheSteamAppInfo(System.IO.Path.Combine(cacheFolderPath, "appdetails", (info.AppId + ".json")), json);
                if (!res) success = false;

                return success;
            }
            catch(Exception e) {
                return false;
            }
        }

        return false;
    }

    public static bool CacheSteamAppInfo(string infoCacheFilePath, string fileContent)
    {
        System.IO.File.WriteAllText(infoCacheFilePath, fileContent);
        if (System.IO.File.Exists(infoCacheFilePath))
        {
            return true;
        }

        return false;
    }

    public static async Task<(bool Success, SteamAppInfo info)> GetSteamAppInfo(SteamAppInfoParser steamAppInfoParser, string infoCacheFilePath, string appid)
    {
        if(!System.IO.File.Exists(infoCacheFilePath))
            return (false, null);

        System.IO.FileInfo info = new System.IO.FileInfo(infoCacheFilePath);

        if (info.Length == 0)
            System.IO.File.Delete(infoCacheFilePath);

        var result = await SafeReadFileAllBytesWithRetry(infoCacheFilePath);
        
        if (result.Success)
        {
            byte[] fileBytes = result.Data;
            string appInfoText = Encoding.UTF8.GetString(fileBytes);

            try
            {
                SteamAppInfoResult res = steamAppInfoParser.ParseSingle(appInfoText);
                
                return (true, res.AppInfo);
            }
            catch(Exception e)
            {
                return (false, null);
            }
        }
        else
        {
            return (false, null);
            // "couldn't read the local file: " + filePath;
            // should be http request here
        }
    }

}