using System;
using System.Globalization;

namespace TagOfChaos.Networking
{
    // 방장이 살아 있다는 표시(Request1127 R6). 방장 게임이 IntervalSeconds마다 로비 데이터 "hb"에 지금 시각(유닉스 초)을 자동으로 쓴다
    // — 사람이 무엇을 하든 상관없다. 방 목록은 StaleSeconds 넘게 갱신되지 않은 방(튕김·강제 종료·연결 끊김)을 숨긴다.
    public sealed class LobbyHeartbeat
    {
        public const int IntervalSeconds = 30;
        public const int StaleSeconds = 90;

        private long nextAt;

        public static long UnixNow => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        public static string Format(long unix) => unix.ToString(CultureInfo.InvariantCulture);

        public static long Parse(string text) =>
            long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out long v) ? v : 0;

        public static bool IsStale(long heartbeat, long now) => now - heartbeat > StaleSeconds;

        // 쓸 때가 되었으면 true(방장만 부른다)
        public bool Due(long now)
        {
            if (now < nextAt) return false;
            nextAt = now + IntervalSeconds;
            return true;
        }

        public void Reset() => nextAt = 0;
    }
}
