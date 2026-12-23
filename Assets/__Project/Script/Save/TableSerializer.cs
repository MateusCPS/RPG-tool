using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;

public static class TableSerializer
{
    public const int CurrentFormat = 2;

    static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
    {
        ContractResolver = new CamelCasePropertyNamesContractResolver(),
        Formatting = Formatting.Indented,
        MissingMemberHandling = MissingMemberHandling.Ignore,
        DateTimeZoneHandling = DateTimeZoneHandling.Utc,
    };
    
    static readonly Dictionary<int, Action<JObject>> Migrations = new Dictionary<int, Action<JObject>>
    {
        { 1, MoveTimeToScenes }
    };

    static void MoveTimeToScenes(JObject root)
    {
        JToken time = root["timeOfDay"];
        if (time == null) return;

        root.Remove("timeOfDay");
        if (!(root["maps"] is JArray scenes)) return;
        foreach (JToken scene in scenes)
            if (scene is JObject) scene["timeOfDay"] = time.DeepClone();
    }

    public static string ToJson(TableDocument table) => JsonConvert.SerializeObject(table, Settings);

    public static TableDocument FromJson(string json)
    {
        JObject root;
        try
        {
            root = JObject.Parse(json);
        }
        catch (JsonException e)
        {
            throw new SaveCorruptException("O arquivo da mesa está danificado.", e);
        }

        JToken formatToken = root["format"];
        int format = formatToken != null && formatToken.Type == JTokenType.Integer ? (int)formatToken : 0;
        if (format < 1) throw new SaveCorruptException("O arquivo não informa a versão do formato.", null);
        if (format > CurrentFormat) throw new SaveTooNewException(format);

        while (format < CurrentFormat)          // migração em cadeia: 1→2→3...
        {
            Migrations[format](root);
            format++;
            root["format"] = format;
        }

        try
        {
            return root.ToObject<TableDocument>(JsonSerializer.Create(Settings));
        }
        catch (JsonException e)
        {
            throw new SaveCorruptException("O arquivo da mesa está danificado.", e);
        }
    }
}
