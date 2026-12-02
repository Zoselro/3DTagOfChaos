using System.Collections.Generic;

namespace TagOfChaos.Networking
{
    // 방 목록 후보 한 줄(Request1127 K4) — 서버 없는 로비의 목록에서 읽은 값
    public readonly struct LobbyCandidate
    {
        public readonly string Key;
        public readonly string Name;
        public readonly string Protocol;
        public readonly ulong Owner;      // 로비 데이터 "owner"(목록에서는 주인을 직접 읽을 수 없다). 0 = 모름
        public readonly int Members;
        public readonly int MaxMembers;
        public readonly long Heartbeat;   // 유닉스 초. 0 = 없음
        public readonly bool Open;

        public LobbyCandidate(string key, string name, string protocol, ulong owner, int members, int maxMembers, long heartbeat, bool open)
        {
            Key = key;
            Name = name;
            Protocol = protocol;
            Owner = owner;
            Members = members;
            MaxMembers = maxMembers;
            Heartbeat = heartbeat;
            Open = open;
        }
    }

    public readonly struct LobbyFilterContext
    {
        public readonly ulong Local;
        public readonly string Protocol;
        public readonly long Now;

        public LobbyFilterContext(ulong local, string protocol, long now)
        {
            Local = local;
            Protocol = protocol;
            Now = now;
        }
    }

    // 목록 거르기 조건 하나(상속 — 새 조건은 클래스 하나를 더한다)
    public abstract class LobbyListFilter
    {
        public abstract bool Accept(in LobbyCandidate candidate, in LobbyFilterContext context);
        public virtual string Reason => GetType().Name;
    }

    // 아무도 없는 로비
    public sealed class EmptyLobbyFilter : LobbyListFilter
    {
        public override bool Accept(in LobbyCandidate candidate, in LobbyFilterContext context) => candidate.Members > 0;
        public override string Reason => "no members";
    }

    // 내 계정이 주인인 로비 = 같은 계정의 다른 프로세스(에디터 등)가 남긴 것. 들어가면 같은 ID 두 개가 섞여 꼬인다(R4)
    public sealed class SelfOwnedLobbyFilter : LobbyListFilter
    {
        public override bool Accept(in LobbyCandidate candidate, in LobbyFilterContext context) =>
            candidate.Owner == 0 || candidate.Owner != context.Local;
        public override string Reason => "owned by this account (another process on this PC?)";
    }

    // 빌드 버전이 다른 로비(메시지 형식이 다를 수 있다)
    public sealed class ProtocolLobbyFilter : LobbyListFilter
    {
        public override bool Accept(in LobbyCandidate candidate, in LobbyFilterContext context) =>
            string.IsNullOrEmpty(context.Protocol) || candidate.Protocol == context.Protocol;
        public override string Reason => "different build version";
    }

    // 방장이 살아 있다는 표시가 오래된 로비(튕김·강제 종료)
    public sealed class StaleHeartbeatFilter : LobbyListFilter
    {
        public override bool Accept(in LobbyCandidate candidate, in LobbyFilterContext context) =>
            candidate.Heartbeat > 0 && !LobbyHeartbeat.IsStale(candidate.Heartbeat, context.Now);
        public override string Reason => "host heartbeat is stale";
    }

    // 후보를 조건들로 걸러 감싸는 층 방 목록(RoomListing)으로 만든다(다형성 — 조건이 무엇인지 모른다)
    public sealed class LobbyDirectory
    {
        private readonly LobbyListFilter[] filters;
        private readonly int[] hiddenBy;
        private readonly string mode;

        public LobbyDirectory(string mode) : this(mode,
            new EmptyLobbyFilter(), new SelfOwnedLobbyFilter(), new ProtocolLobbyFilter(), new StaleHeartbeatFilter()) { }

        public LobbyDirectory(string mode, params LobbyListFilter[] filters)
        {
            this.mode = mode;
            this.filters = filters ?? new LobbyListFilter[0];
            hiddenBy = new int[this.filters.Length];
        }

        public int LastHidden { get; private set; } // 시험·로그용
        public int FilterCount => filters.Length;
        public string ReasonOf(int filter) => filters[filter].Reason;
        public int LastHiddenBy(int filter) => hiddenBy[filter]; // Request1202 #4: 조건별 숨긴 수(진단 한 줄용)

        public void Build(IReadOnlyList<LobbyCandidate> raw, in LobbyFilterContext context, List<RoomListing> output)
        {
            output.Clear();
            LastHidden = 0;
            for (int f = 0; f < hiddenBy.Length; f++) hiddenBy[f] = 0;
            for (int i = 0; i < raw.Count; i++)
            {
                int rejected = FirstRejecting(raw[i], context);
                if (rejected >= 0)
                {
                    LastHidden++;
                    hiddenBy[rejected]++;
                    LobbyTrace.Note("Hid lobby '" + raw[i].Name + "' (" + filters[rejected].Reason + ")");
                    continue;
                }
                output.Add(new RoomListing(raw[i].Key, raw[i].Name, raw[i].Members, raw[i].MaxMembers, raw[i].Open, mode));
            }
        }

        private int FirstRejecting(in LobbyCandidate candidate, in LobbyFilterContext context)
        {
            for (int f = 0; f < filters.Length; f++)
                if (!filters[f].Accept(candidate, context)) return f;
            return -1;
        }
    }
}
