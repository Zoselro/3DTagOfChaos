using System.Text;
using UnityEngine;

namespace TagOfChaos.Networking
{
    // 로비 진단 한 줄(Request1127 K0). 개발 빌드·에디터에서만 찍는다. Steam ID는 개인 식별값이라 끝 4자리만 남긴다 — 로그를 그대로 공유해도 되게.
    public static class LobbyTrace
    {
        private static int enabled = -1; // -1 = 아직 모름(유니티 값은 처음 쓸 때 읽는다)

        public static bool Enabled
        {
            get
            {
                if (enabled < 0) enabled = Debug.isDebugBuild || Application.isEditor ? 1 : 0;
                return enabled == 1;
            }
            set => enabled = value ? 1 : 0;
        }

        public static int Count { get; private set; } // 시험용

        public static string Short(ulong id) => id == 0 ? "-" : "~" + (id % 10000).ToString("D4");

        public static string Describe(in LobbyView view)
        {
            var sb = new StringBuilder(160);
            sb.Append("lobby ").Append(Short(view.Lobby))
              .Append(" owner ").Append(Short(view.Owner))
              .Append(" me ").Append(Short(view.Local))
              .Append(" members [");
            for (int i = 0; i < view.Members.Count; i++) sb.Append(i > 0 ? "," : "").Append(Short(view.Members[i]));
            sb.Append("] slots ").Append(ShortSlots(view.SlotsText));
            return sb.ToString();
        }

        public static void Note(string what, in LobbyView view)
        {
            if (Enabled) Write(what + " | " + Describe(view));
        }

        public static void Note(string message)
        {
            if (Enabled) Write(message);
        }

        // Request1202 #4: 출시 빌드에도 남기는 요약 한 줄(방 목록 결과 등 — 드물게만 부른다)
        public static void Summary(string message) => Write(message);

        private static void Write(string message)
        {
            Count++;
            Debug.Log("[SteamLobby] " + message);
        }

        // "#=3;7656119…1234=1;…" → "#=3 ~1234=1 …"
        private static string ShortSlots(string text)
        {
            if (string.IsNullOrEmpty(text)) return "-";
            var sb = new StringBuilder(text.Length);
            foreach (string pair in text.Split(';'))
            {
                int eq = pair.IndexOf('=');
                if (eq <= 0) continue;
                string key = pair.Substring(0, eq);
                if (sb.Length > 0) sb.Append(' ');
                sb.Append(ulong.TryParse(key, out ulong id) ? Short(id) : key).Append(pair, eq, pair.Length - eq);
            }
            return sb.ToString();
        }
    }
}
