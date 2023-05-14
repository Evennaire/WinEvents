using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WinEvents
{
    public class TupleConverter : Newtonsoft.Json.JsonConverter
    {
        public override bool CanConvert(Type objectType)
        {
            return objectType == typeof(Tuple<String, String>);
        }

        public override object ReadJson(Newtonsoft.Json.JsonReader reader, Type objectType, object existingValue, Newtonsoft.Json.JsonSerializer serializer)
        {
            dynamic jsonObject = serializer.Deserialize(reader);
            return new Tuple<string, string>(jsonObject.Item1, jsonObject.Item2);
        }

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            Tuple<string, string> tuple = (Tuple<string, string>)value;
            serializer.Serialize(writer, new { Item1 = tuple.Item1, Item2=tuple.Item2});
        }
    }
}
