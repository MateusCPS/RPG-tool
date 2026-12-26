using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;

public static class SheetSerializer
{
    public const int CurrentFormat = 1;
    const string Damaged = "O arquivo da ficha está danificado.";

    static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
    {
        ContractResolver = new CamelCasePropertyNamesContractResolver(),
        Formatting = Formatting.Indented,
        MissingMemberHandling = MissingMemberHandling.Ignore,
        DateTimeZoneHandling = DateTimeZoneHandling.Utc,
    };

    public static CharacterSheet Copy(CharacterSheet sheet) => FromJson(ToJson(sheet));

    public static string ToJson(CharacterSheet sheet) => JsonConvert.SerializeObject(sheet, Settings);

    public static CharacterSheet FromJson(string json)
    {
        try
        {
            JObject root = JObject.Parse(json);
            JToken formatToken = root["format"];
            int format = formatToken != null && formatToken.Type == JTokenType.Integer ? (int)formatToken : 0;
            if (format < 1) throw new SaveCorruptException("O arquivo não informa a versão do formato.", null);
            if (format > CurrentFormat) throw new SaveTooNewException(format, "Esta ficha");

            return SheetRules.Clean(root.ToObject<CharacterSheet>(JsonSerializer.Create(Settings)));
        }
        catch (Exception e) when (e is JsonException || e is OverflowException || e is FormatException)
        {
            throw new SaveCorruptException(Damaged, e);
        }
    }
}
