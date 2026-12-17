using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace AiQc.Core.Extentions;

public static class JsonExtension
{
    public static T? TryDeserialize<T>(this string str)
    {
        return string.IsNullOrEmpty(str) ? default : JsonConvert.DeserializeObject<T>(str);
    }

    public static T? TryDeserialize<T>(this string str, JsonSerializerSettings settings)
    {
        return string.IsNullOrEmpty(str) ? default : JsonConvert.DeserializeObject<T>(str, settings);
    }


    public static string JsonSerializeObject<T>(this T obj)
    {
        if (obj == null)
        {
            return string.Empty;
        }

        return JsonConvert.SerializeObject(obj, Formatting.None,
            new JsonSerializerSettings
            {
                NullValueHandling = NullValueHandling.Ignore,
                MissingMemberHandling = MissingMemberHandling.Ignore,
            });
    }




    public class WritablePropertiesOnlyResolver : DefaultContractResolver
    {
        protected override IList<JsonProperty> CreateProperties(Type type, MemberSerialization memberSerialization)
        {
            IList<JsonProperty> props = base.CreateProperties(type, memberSerialization);
            return props.Where(p => p.Writable).ToList();
        }
    }

    public static WritablePropertiesOnlyResolver DefaultWritablePropertiesOnlyResolver = new WritablePropertiesOnlyResolver();


    public static string JsonSerializeObject<T>(T obj, int maxDepth)
    {
        if (obj == null)
        {
            return string.Empty;
        }

        return JsonConvert.SerializeObject(obj, Formatting.None,
            new JsonSerializerSettings
            {
                NullValueHandling = NullValueHandling.Ignore,
                MissingMemberHandling = MissingMemberHandling.Ignore,
                ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
                MaxDepth = maxDepth,
                ContractResolver = DefaultWritablePropertiesOnlyResolver
            });
    }

    public static T JsonDeserializeObject<T>(string json)
    {
        if (string.IsNullOrEmpty(json))
        {
            return default;
        }

        return JsonConvert.DeserializeObject<T>(json);
    }

    public static object JsonDeserializeObject(string json, Type type)
    {
        return JsonConvert.DeserializeObject(json, type);
    }
}
