/*
 * MiniJson — single-file, no-dependency JSON parser/serializer.
 * Adapted from the public-domain MiniJson by Calvin Rien
 * (https://gist.github.com/darktable/1411710).
 *
 * Parse returns nested System.Collections.Generic.Dictionary<string, object>
 * (for {...}) and List<object> (for [...]). Numbers become long or double;
 * strings stay strings; booleans become bool; null stays null.
 *
 * This is intentionally NOT a full JSON-RFC implementation — it's the
 * cheapest path to getting an envelope file into a Dictionary tree at
 * runtime in Unity without pulling in Newtonsoft. When you later migrate to
 * ScriptableObjects, this file becomes dead weight and you delete it.
 */
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace ArcadeForge.Runtime
{
    public static class MiniJson
    {
        public static object Deserialize(string json)
        {
            if (json == null) return null;
            return Parser.Parse(json);
        }

        public static string Serialize(object obj) => Serializer.Serialize(obj);

        sealed class Parser : IDisposable
        {
            const string WHITE_SPACE = " \t\n\r";
            const string WORD_BREAK = " \t\n\r{}[],:\"";

            StringReader _json;

            Parser(string jsonString) { _json = new StringReader(jsonString); }

            public static object Parse(string jsonString)
            {
                using var instance = new Parser(jsonString);
                return instance.ParseValue();
            }

            public void Dispose()
            {
                _json.Dispose();
                _json = null;
            }

            Dictionary<string, object> ParseObject()
            {
                var table = new Dictionary<string, object>();
                _json.Read(); // ditch opening brace
                while (true)
                {
                    switch (NextToken)
                    {
                        case Token.NONE: return null;
                        case Token.COMMA: continue;
                        case Token.CURLY_CLOSE: return table;
                        default:
                            string name = ParseString();
                            if (name == null) return null;
                            if (NextToken != Token.COLON) return null;
                            _json.Read(); // ditch the colon
                            table[name] = ParseValue();
                            break;
                    }
                }
            }

            List<object> ParseArray()
            {
                var array = new List<object>();
                _json.Read(); // ditch opening bracket
                bool parsing = true;
                while (parsing)
                {
                    Token nextToken = NextToken;
                    switch (nextToken)
                    {
                        case Token.NONE: return null;
                        case Token.COMMA: continue;
                        case Token.SQUARED_CLOSE: parsing = false; break;
                        default:
                            array.Add(ParseByToken(nextToken));
                            break;
                    }
                }
                return array;
            }

            object ParseValue()
            {
                Token nextToken = NextToken;
                return ParseByToken(nextToken);
            }

            object ParseByToken(Token token)
            {
                switch (token)
                {
                    case Token.STRING: return ParseString();
                    case Token.NUMBER: return ParseNumber();
                    case Token.CURLY_OPEN: return ParseObject();
                    case Token.SQUARED_OPEN: return ParseArray();
                    case Token.TRUE: return true;
                    case Token.FALSE: return false;
                    case Token.NULL: return null;
                    default: return null;
                }
            }

            string ParseString()
            {
                var s = new StringBuilder();
                _json.Read(); // ditch opening quote
                bool parsing = true;
                while (parsing)
                {
                    if (_json.Peek() == -1) break;
                    char c = NextChar;
                    switch (c)
                    {
                        case '"': parsing = false; break;
                        case '\\':
                            if (_json.Peek() == -1) { parsing = false; break; }
                            c = NextChar;
                            switch (c)
                            {
                                case '"':
                                case '\\':
                                case '/': s.Append(c); break;
                                case 'b': s.Append('\b'); break;
                                case 'f': s.Append('\f'); break;
                                case 'n': s.Append('\n'); break;
                                case 'r': s.Append('\r'); break;
                                case 't': s.Append('\t'); break;
                                case 'u':
                                    var hex = new char[4];
                                    for (int i = 0; i < 4; i++) hex[i] = NextChar;
                                    s.Append((char)Convert.ToInt32(new string(hex), 16));
                                    break;
                            }
                            break;
                        default: s.Append(c); break;
                    }
                }
                return s.ToString();
            }

            object ParseNumber()
            {
                string number = NextWord;
                if (number.IndexOf('.') == -1 && number.IndexOf('e') == -1 && number.IndexOf('E') == -1)
                {
                    long.TryParse(number, NumberStyles.Any, CultureInfo.InvariantCulture, out long parsedInt);
                    return parsedInt;
                }
                double.TryParse(number, NumberStyles.Any, CultureInfo.InvariantCulture, out double parsedDouble);
                return parsedDouble;
            }

            void EatWhitespace()
            {
                while (WHITE_SPACE.IndexOf(PeekChar) != -1)
                {
                    _json.Read();
                    if (_json.Peek() == -1) break;
                }
            }

            char PeekChar => Convert.ToChar(_json.Peek());
            char NextChar => Convert.ToChar(_json.Read());

            string NextWord
            {
                get
                {
                    var word = new StringBuilder();
                    while (WORD_BREAK.IndexOf(PeekChar) == -1)
                    {
                        word.Append(NextChar);
                        if (_json.Peek() == -1) break;
                    }
                    return word.ToString();
                }
            }

            Token NextToken
            {
                get
                {
                    EatWhitespace();
                    if (_json.Peek() == -1) return Token.NONE;
                    switch (PeekChar)
                    {
                        case '{': return Token.CURLY_OPEN;
                        case '}': _json.Read(); return Token.CURLY_CLOSE;
                        case '[': return Token.SQUARED_OPEN;
                        case ']': _json.Read(); return Token.SQUARED_CLOSE;
                        case ',': _json.Read(); return Token.COMMA;
                        case '"': return Token.STRING;
                        case ':': return Token.COLON;
                        case '0': case '1': case '2': case '3': case '4':
                        case '5': case '6': case '7': case '8': case '9':
                        case '-': return Token.NUMBER;
                    }
                    string word = NextWord;
                    switch (word)
                    {
                        case "false": return Token.FALSE;
                        case "true": return Token.TRUE;
                        case "null": return Token.NULL;
                    }
                    return Token.NONE;
                }
            }

            enum Token { NONE, CURLY_OPEN, CURLY_CLOSE, SQUARED_OPEN, SQUARED_CLOSE, COLON, COMMA, STRING, NUMBER, TRUE, FALSE, NULL }
        }

        sealed class Serializer
        {
            StringBuilder _builder = new StringBuilder();
            public static string Serialize(object obj)
            {
                var s = new Serializer();
                s.SerializeValue(obj);
                return s._builder.ToString();
            }

            void SerializeValue(object value)
            {
                if (value == null) { _builder.Append("null"); return; }
                if (value is string str) { SerializeString(str); return; }
                if (value is bool b) { _builder.Append(b ? "true" : "false"); return; }
                if (value is IList<object> list) { SerializeArray(list); return; }
                if (value is IDictionary<string, object> dict) { SerializeObject(dict); return; }
                if (value is char c) { SerializeString(c.ToString()); return; }
                SerializeOther(value);
            }

            void SerializeObject(IDictionary<string, object> obj)
            {
                _builder.Append('{');
                bool first = true;
                foreach (var kv in obj)
                {
                    if (!first) _builder.Append(',');
                    SerializeString(kv.Key);
                    _builder.Append(':');
                    SerializeValue(kv.Value);
                    first = false;
                }
                _builder.Append('}');
            }

            void SerializeArray(IList<object> arr)
            {
                _builder.Append('[');
                bool first = true;
                foreach (var v in arr)
                {
                    if (!first) _builder.Append(',');
                    SerializeValue(v);
                    first = false;
                }
                _builder.Append(']');
            }

            void SerializeString(string s)
            {
                _builder.Append('"');
                foreach (var c in s)
                {
                    switch (c)
                    {
                        case '"': _builder.Append("\\\""); break;
                        case '\\': _builder.Append("\\\\"); break;
                        case '\b': _builder.Append("\\b"); break;
                        case '\f': _builder.Append("\\f"); break;
                        case '\n': _builder.Append("\\n"); break;
                        case '\r': _builder.Append("\\r"); break;
                        case '\t': _builder.Append("\\t"); break;
                        default:
                            int cp = Convert.ToInt32(c);
                            if (cp >= 32 && cp <= 126) _builder.Append(c);
                            else _builder.Append("\\u").Append(cp.ToString("x4"));
                            break;
                    }
                }
                _builder.Append('"');
            }

            void SerializeOther(object v)
            {
                if (v is float f) _builder.Append(f.ToString("R", CultureInfo.InvariantCulture));
                else if (v is double d) _builder.Append(d.ToString("R", CultureInfo.InvariantCulture));
                else if (v is decimal m) _builder.Append(m.ToString(CultureInfo.InvariantCulture));
                else _builder.Append(Convert.ToString(v, CultureInfo.InvariantCulture));
            }
        }
    }

    /// <summary>Convenience accessors over the Dictionary/List tree MiniJson hands back.</summary>
    public static class JsonExt
    {
        public static Dictionary<string, object> AsObj(this object o) => o as Dictionary<string, object>;
        public static List<object> AsArr(this object o) => o as List<object>;
        public static string AsStr(this object o) => o as string;
        public static double AsNum(this object o)
        {
            if (o is double d) return d;
            if (o is long l) return l;
            if (o is int i) return i;
            if (o is float f) return f;
            return 0;
        }
        public static bool AsBool(this object o) => o is bool b && b;

        public static object Get(this Dictionary<string, object> d, string key)
        {
            if (d == null) return null;
            d.TryGetValue(key, out var v);
            return v;
        }

        public static T GetOr<T>(this Dictionary<string, object> d, string key, T fallback)
        {
            if (d == null) return fallback;
            if (!d.TryGetValue(key, out var v) || v == null) return fallback;
            try { return (T)Convert.ChangeType(v, typeof(T), CultureInfo.InvariantCulture); }
            catch { return fallback; }
        }
    }
}
