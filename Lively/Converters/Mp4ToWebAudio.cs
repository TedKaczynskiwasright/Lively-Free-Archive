using Lively.Models;
using Lively.Models.Enums;
using Newtonsoft.Json;
using System.IO;
using System.Threading.Tasks;

namespace Lively.Converters
{
    public static class MP4TOWEBAUDIO
    {
        public static async Task ConvertAsync(string livelyInfoFolderPath, WallpaperType targetType = WallpaperType.mp4audio)
        {
            string infoPath = Path.Combine(livelyInfoFolderPath, "LivelyInfo.json");
            if (!File.Exists(infoPath))
                return;

            string json = await File.ReadAllTextAsync(infoPath);
            var info = JsonConvert.DeserializeObject<LivelyInfoModel>(json);
            if (info is null)
                return;

            info.Type = targetType;
            await File.WriteAllTextAsync(infoPath, JsonConvert.SerializeObject(info, Formatting.Indented));
        }
    }
}
