using MelonLoader;

namespace Aporia
{
    internal static class Log
    {
        private static MelonLogger.Instance _l;
        public static void Init(MelonLogger.Instance l) => _l = l;
        public static void Msg(string s) => _l?.Msg(s);
        public static void Warn(string s) => _l?.Warning(s);
        public static void Error(string s, System.Exception e = null) => _l?.Error(e == null ? s : s + ": " + e);
    }
}
