using System;
using UnityEngine;

namespace TagOfChaos.Networking
{
    // 스위치(§114.1·§115.4.10). 고르는 순서: 실행 옵션(-net photon|steam|local) > 에디터 설정 > 빌드 기본값.
    // 빌드 기본값: 출시 빌드 = Steam(NET_STEAM일 때), 개발 빌드·에디터 = Photon(NET_PHOTON일 때), 둘 다 없으면 Local.
    public static class NetBackendFactory
    {
        public const string ArgName = "-net";
        public const string EditorPrefKey = "TagOfChaos.NetMode";

        public const string SourceArgument = "argument";
        public const string SourceEditor = "editor";
        public const string SourceBuild = "build";
        public const string SourceFallback = "fallback";

        // 마지막으로 만든 백엔드를 무엇이 골랐는지(로그·시험용)
        public static string LastSource { get; private set; }

        public static string BuildDefault
        {
            get
            {
#if NET_STEAM && !UNITY_EDITOR && !DEVELOPMENT_BUILD
                return NetModes.Steam;
#elif NET_PHOTON
                return NetModes.Photon;
#elif NET_STEAM
                return NetModes.Steam;
#else
                return NetModes.Local;
#endif
            }
        }

        // 에디터 메뉴(TagOfChaos/Network)에서 고른 값. 빌드에서는 없다.
        public static string EditorMode
        {
            get
            {
#if UNITY_EDITOR
                return UnityEditor.EditorPrefs.GetString(EditorPrefKey, string.Empty);
#else
                return null;
#endif
            }
        }

        public static INetBackend Create()
        {
            string mode = ResolveMode(Environment.GetCommandLineArgs(), EditorMode, BuildDefault, out string source);
            if (TryCreateSafe(mode, out INetBackend backend, out string why))
            {
                LastSource = source;
                return backend;
            }

            // 빌드에 없거나 시작하지 못한 방식(예: Steam이 꺼져 있음) → 빌드 기본값 → Local
            string fallback = BuildDefault;
            Debug.LogError("[Net] Network mode '" + mode + "' (" + source + ") could not start: " + why + " Using '" + fallback + "'.");
            LastSource = SourceFallback;
            if (!string.Equals(mode, fallback, StringComparison.OrdinalIgnoreCase) && TryCreateSafe(fallback, out backend, out _))
                return backend;
            return new LocalBackend();
        }

        private static bool TryCreateSafe(string mode, out INetBackend backend, out string why)
        {
            backend = null;
            why = "not in this build.";
            if (!NetBackendRegistry.IsAvailable(mode)) return false;
            try
            {
                return NetBackendRegistry.TryCreate(mode, out backend);
            }
            catch (Exception e)
            {
                why = e.Message;
                return false;
            }
        }

        // 순수 함수(시험용): 무엇이 골라지는지만 계산한다
        public static string ResolveMode(string[] args, string editorMode, string buildMode, out string source)
        {
            string fromArg = ReadArg(args);
            if (!string.IsNullOrEmpty(fromArg))
            {
                source = SourceArgument;
                return fromArg.ToLowerInvariant();
            }
            if (!string.IsNullOrEmpty(editorMode))
            {
                source = SourceEditor;
                return editorMode.ToLowerInvariant();
            }
            source = SourceBuild;
            return string.IsNullOrEmpty(buildMode) ? NetModes.Local : buildMode.ToLowerInvariant();
        }

        // "-net steam" 또는 "-net=steam"
        public static string ReadArg(string[] args)
        {
            if (args == null) return null;
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                if (string.IsNullOrEmpty(a)) continue;
                if (string.Equals(a, ArgName, StringComparison.OrdinalIgnoreCase))
                    return i + 1 < args.Length ? args[i + 1] : null;
                if (a.StartsWith(ArgName + "=", StringComparison.OrdinalIgnoreCase))
                    return a.Substring(ArgName.Length + 1);
            }
            return null;
        }
    }
}
