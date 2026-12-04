using System;

namespace EggRescue
{
    [Serializable]
    public sealed class CaseAction
    {
        public string id, target, label, objective, puzzle, question, track;
        public string[] requires, any, until, unlessAny, lines, after, grants, notes, answers, wrong;
        public int count, unlessCount, price, correct;
        public bool optional;

        public static int Count(string[] ids, Func<string,bool> has)
        {
            int n = 0;
            if (ids != null) foreach (var id in ids) if (has(id)) n++;
            return n;
        }

        public bool Available(Func<string,bool> has)
        {
            return !has(id) && Count(until,has) == 0 &&
                (requires == null || Count(requires,has) == requires.Length) &&
                (any == null || any.Length == 0 || Count(any,has) >= Math.Max(1,count)) &&
                (unlessAny == null || unlessAny.Length == 0 || Count(unlessAny,has) < Math.Max(1,unlessCount));
        }

        // Optional clauses are evaluated separately for each line, before it is shown or filed.
        public static string ReadLine(string line, Func<string,bool> has)
        {
            if (string.IsNullOrEmpty(line)) return null;
            while (line.StartsWith("[",StringComparison.Ordinal))
            {
                int end = line.IndexOf(']');
                if (end < 1) break;
                string key = line.Substring(1,end-1);
                bool no = key.StartsWith("!",StringComparison.Ordinal);
                if (has(no ? key.Substring(1) : key) == no) return null;
                line = line.Substring(end+1).TrimStart();
            }
            return line;
        }
    }

    [Serializable] public sealed class CaseScript { public CaseAction[] actions; }
}
