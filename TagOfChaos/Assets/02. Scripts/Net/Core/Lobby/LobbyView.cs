using System.Collections.Generic;

namespace TagOfChaos.Networking
{
    // 한 순간의 로비 사본(Request1127 K1). 서버 없는 로비(Steam)는 이 PC가 가진 사본만 읽을 수 있고, 들어간 직후의 사본은
    // 덜 와 있을 수 있다(주인 = 나, 멤버 = 나만으로 보임 — R1). 판단 규칙(HostTracker·JoinGate·SlotTable)은 이 값만 보고 정한다.
    public readonly struct LobbyView
    {
        public readonly ulong Lobby;
        public readonly ulong Local;
        public readonly ulong Owner;                 // 0 = 아직 모름
        public readonly IReadOnlyList<ulong> Members;
        public readonly string SlotsText;

        public LobbyView(ulong lobby, ulong local, ulong owner, IReadOnlyList<ulong> members, string slotsText)
        {
            Lobby = lobby;
            Local = local;
            Owner = owner;
            Members = members ?? System.Array.Empty<ulong>();
            SlotsText = slotsText;
        }

        public bool Has(ulong id)
        {
            if (id == 0) return false;
            for (int i = 0; i < Members.Count; i++)
                if (Members[i] == id) return true;
            return false;
        }
    }

    // 로비 데이터 키(Request1127). 로비 데이터에는 작고 드물게 바뀌는 값만 둔다.
    public static class LobbyKeys
    {
        public const string Slots = "net.slots";              // 자리 번호표(SlotTable 글)
        public const string Name = "name";                    // 방 이름
        public const string Game = "game";                    // 게임 이름(개발용 앱 480은 여러 게임이 같이 쓴다)
        public const string Protocol = RoomSpec.ProtocolKey;  // 빌드 버전 — 같은 버전끼리만 보인다
        public const string Open = "open";                    // "1" 들어올 수 있음 / "0" 닫힘
        public const string Owner = "owner";                  // 방장 ID(목록에서 '내 계정의 방'을 거르는 데 — 목록에서는 주인을 직접 읽을 수 없다)
        public const string Heartbeat = "hb";                 // 방장이 살아 있다는 표시(유닉스 초)
        public const string Scene = "curScn";                 // 방의 씬(ReplicatedSceneSync.RoomSceneKey와 같은 이름)
    }
}
