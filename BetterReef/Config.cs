#region

extern alias PLib;
using Newtonsoft.Json;
using PLib::PeterHan.PLib.Options;

#endregion

namespace BetterReef;

[ConfigFile(SharedConfigLocation: true)]
[JsonObject(MemberSerialization.OptIn)]
public class Config : SingletonOptions<Config>
{
    [Option("STRINGS.CONFIG.TITLE")]
    [JsonProperty]
    public bool EnablePeriodicTides { get; set; } = true;
}
