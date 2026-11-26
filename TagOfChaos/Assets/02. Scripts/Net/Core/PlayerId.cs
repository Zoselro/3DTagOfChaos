using System;

namespace TagOfChaos.Networking
{
    // 플레이어 번호(§115.4.1). Photon: ActorNumber, Steam: SteamID(64비트)를 같은 자리에 담는다.
    // 게임 코드는 안의 값을 몰라도 된다 — 같은지 비교·딕셔너리 키·직렬화만 한다.
    public readonly struct PlayerId : IEquatable<PlayerId>
    {
        private readonly ulong value;

        public static readonly PlayerId None = default;

        internal PlayerId(ulong value) { this.value = value; }

        // 백엔드 안에서만 원래 값을 꺼낸다
        internal ulong Raw => value;

        public bool IsValid => value != 0UL;

        public bool Equals(PlayerId other) => value == other.value;
        public override bool Equals(object obj) => obj is PlayerId other && Equals(other);
        public override int GetHashCode() => value.GetHashCode();
        public static bool operator ==(PlayerId a, PlayerId b) => a.value == b.value;
        public static bool operator !=(PlayerId a, PlayerId b) => a.value != b.value;

        public void Write(NetWriter writer) => writer.WriteULong(value);
        public static PlayerId Read(NetReader reader) => new PlayerId(reader.ReadULong());

        public override string ToString() => value.ToString();
    }

    // PhotonView.ViewID 대체(§115.4.7) — 방장이 나눠 주는 개체 번호. S4에서 쓴다.
    public readonly struct NetObjectId : IEquatable<NetObjectId>
    {
        public readonly int Value;

        public NetObjectId(int value) { Value = value; }

        public bool IsValid => Value > 0;
        public bool Equals(NetObjectId other) => Value == other.Value;
        public override bool Equals(object obj) => obj is NetObjectId other && Equals(other);
        public override int GetHashCode() => Value;
        public static bool operator ==(NetObjectId a, NetObjectId b) => a.Value == b.Value;
        public static bool operator !=(NetObjectId a, NetObjectId b) => a.Value != b.Value;
        public override string ToString() => Value.ToString();
    }
}
