namespace TagOfChaos.Networking
{
    // 방 목록 요청 원인(Request1202 #4 진단 한 줄용)
    public enum LobbyListReason : byte
    {
        Browse,     // 로비 화면을 열거나 새로고침
        QuickJoin,  // 빠른 입장
        Retry,      // 방을 나온 직후 0건이라 다시 묻기
    }

    // Request1202 #4: 방을 나온 직후 서버 없는 로비 목록이 잠시 0건으로 오는 일이 있다 — 그때만 몇 번 다시 묻는다(순수 규칙).
    public static class LobbyListRetryRules
    {
        public const double Window = 10.0;   // 나온 뒤 이 시간 안의 결과만 다시 묻는다(초)
        public const double Interval = 2.0;  // 다시 묻는 간격(초)
        public const int MaxRetries = 3;

        // visible = 거른 뒤 보이는 방 수, sinceLeft = 방을 나온 뒤 지난 시간(음수 = 나온 적 없음), retriesDone = 이번 나옴 뒤 이미 다시 물은 횟수
        public static bool ShouldRetry(int visible, double sinceLeft, int retriesDone, LobbyListReason reason) =>
            visible == 0
            && reason != LobbyListReason.QuickJoin
            && sinceLeft >= 0.0 && sinceLeft <= Window
            && retriesDone < MaxRetries;
    }

    // 다시 묻기 상태(감싸는 층 안에만 둔다 — 게임 계약 RoomListUpdated는 그대로). 시각은 부르는 쪽의 단조 시계(초).
    public sealed class LobbyListRetry
    {
        private const double InFlightTimeout = 10.0; // 결과가 끝내 오지 않으면 이 뒤로는 요청 중으로 보지 않는다

        private double leftAt = -1.0;
        private double dueAt = -1.0;
        private double requestedAt = -1.0;
        private int retriesDone;

        public int RetriesDone => retriesDone;
        public bool Scheduled => dueAt >= 0.0;

        public void MarkLeft(double now)
        {
            leftAt = now;
            retriesDone = 0;
            dueAt = -1.0;
        }

        public void MarkRequested(double now) => requestedAt = now;

        public bool InFlight(double now) => requestedAt >= 0.0 && now - requestedAt < InFlightTimeout;

        // 결과가 왔다. 다시 물어야 하면 true(다음 요청 시각을 잡는다)
        public bool OnResult(int visible, LobbyListReason reason, double now)
        {
            requestedAt = -1.0;
            double sinceLeft = leftAt >= 0.0 ? now - leftAt : -1.0;
            if (!LobbyListRetryRules.ShouldRetry(visible, sinceLeft, retriesDone, reason))
            {
                dueAt = -1.0;
                return false;
            }
            dueAt = now + LobbyListRetryRules.Interval;
            return true;
        }

        // 지금 다시 물을 때인가(요청 중이면 미룬다 — 앞 요청 결과를 덮어쓰지 않게). true면 한 번 쓴 것으로 센다
        public bool TakeDue(double now)
        {
            if (dueAt < 0.0 || now < dueAt || InFlight(now)) return false;
            dueAt = -1.0;
            retriesDone++;
            return true;
        }
    }
}
