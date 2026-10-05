"""Compare the complete task values, not incidental JSON reflection field order."""
from pathlib import Path
R=Path(__file__).resolve().parents[2]
f=R/'tests/source/TestsCatalog12.cs';s=f.read_text(encoding='utf-8')
needle='    public static void Run()'
insert='''    static object Ordered(object value)
    {
        var map = value as IDictionary<string, object>;
        if (map != null)
        {
            var result = new SortedDictionary<string, object>(StringComparer.Ordinal);
            foreach (var pair in map) result[pair.Key] = Ordered(pair.Value);
            return result;
        }
        var array = value as System.Collections.IList;
        if (array != null) return array.Cast<object>().Select(Ordered).ToArray();
        return value;
    }
    static string Canonical(string text)
    {
        var serializer = new JavaScriptSerializer();
        return serializer.Serialize(Ordered(serializer.DeserializeObject(text)));
    }

'''
assert s.count(needle)==1;s=s.replace(needle,insert+needle)
old='json.Serialize(Store.Load().tasks) == before && File.ReadAllText(file) == "not executed"'
assert s.count(old)==1;s=s.replace(old,'Canonical(json.Serialize(Store.Load().tasks)) == Canonical(before) && File.ReadAllText(file) == "not executed"')
f.write_text(s,encoding='utf-8')
print('Task preservation still compares every field/value and list order; JSON property ordering is ignored.')
