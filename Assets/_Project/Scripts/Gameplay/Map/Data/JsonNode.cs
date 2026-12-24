using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace Novent.Gameplay.Map.Data
{
    /// <summary>
    /// A value of a map file that knows its path, so a missing or mistyped field fails with its full name instead of
    /// a null somewhere in the generator.
    /// </summary>
    internal readonly struct JsonNode
    {
        private readonly JToken _token;
        private readonly string _path;

        public JsonNode(JToken token, string path)
        {
            _token = token;
            _path = path;
        }

        public bool IsMissing => _token == null || _token.Type == JTokenType.Null;

        public JsonNode this[string field]
        {
            get
            {
                JsonNode child = Optional(field);
                return child.IsMissing ? throw new FormatException($"Map data is missing {child._path}.") : child;
            }
        }

        /// <summary>The field, or a node with IsMissing set.</summary>
        public JsonNode Optional(string field)
        {
            if (_token is not JObject parent)
            {
                throw Mistyped("an object");
            }

            return new JsonNode(parent[field], $"{_path}.{field}");
        }

        /// <summary>Elements of a list; a row with an id is named by it in errors.</summary>
        public List<JsonNode> Items()
        {
            if (_token is not JArray array)
            {
                throw Mistyped("a list");
            }

            var items = new List<JsonNode>(array.Count);
            for (int i = 0; i < array.Count; i++)
            {
                items.Add(new JsonNode(array[i], $"{_path}[{NameOf(array[i]) ?? i.ToString()}]"));
            }

            return items;
        }

        public List<T> Map<T>(Func<JsonNode, T> parse)
        {
            List<JsonNode> items = Items();
            var parsed = new List<T>(items.Count);
            foreach (JsonNode item in items)
            {
                parsed.Add(parse(item));
            }

            return parsed;
        }

        /// <summary>Fields of an object used as a table, in file order.</summary>
        public List<KeyValuePair<string, JsonNode>> Fields()
        {
            if (_token is not JObject parent)
            {
                throw Mistyped("an object");
            }

            var fields = new List<KeyValuePair<string, JsonNode>>();
            foreach (JProperty property in parent.Properties())
            {
                fields.Add(new KeyValuePair<string, JsonNode>(property.Name, new JsonNode(property.Value, $"{_path}.{property.Name}")));
            }

            return fields;
        }

        public string Text()
        {
            return _token != null && _token.Type == JTokenType.String ? (string)_token : throw Mistyped("text");
        }

        public double Number()
        {
            bool isNumber = _token != null && (_token.Type == JTokenType.Integer || _token.Type == JTokenType.Float);
            return isNumber ? (double)_token : throw Mistyped("a number");
        }

        public int Int()
        {
            return (int)Number();
        }

        public bool Flag()
        {
            return _token != null && _token.Type == JTokenType.Boolean ? (bool)_token : throw Mistyped("true or false");
        }

        public MapPoint Point()
        {
            return _token is JArray { Count: 2 } pair
                ? new MapPoint((double)pair[0], (double)pair[1])
                : throw Mistyped("a pair [x, z]");
        }

        public MapArea Area()
        {
            return new MapArea(this["Min"].Point(), this["Max"].Point());
        }

        private static string NameOf(JToken token)
        {
            // Every table of the map files keeps its id in the first column.
            return token is JObject row && row.First is JProperty { Value: { Type: JTokenType.String } id } ? (string)id : null;
        }

        private FormatException Mistyped(string expected)
        {
            return new FormatException($"Map data {_path} should be {expected}.");
        }
    }
}
