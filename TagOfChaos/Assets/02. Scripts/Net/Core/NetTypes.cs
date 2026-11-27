using System;

namespace TagOfChaos.Networking
{
    // 네트워크 방식 이름 — 실행 옵션(-net)·에디터 설정·로비 표식에 같은 문자열을 쓴다(§114.1·§115.4.10)
    public static class NetModes
    {
        public const string Photon = "photon";
        public const string Steam = "steam";
        public const string Local = "local";
    }

    // 전송 채널. 신뢰(순서 보장) / 비신뢰(위치처럼 최신 값만 중요) / 음성.
    public enum NetChannel : byte
    {
        Reliable = 0,
        Unreliable = 1,
        Voice = 2,
    }

    // 방식마다 다른 기능. 구체 타입 검사(backend is PhotonBackend) 대신 이것으로 묻는다(§115.3 다형성).
    [Flags]
    public enum NetCapabilities
    {
        None = 0,
        RegionSelect = 1 << 0,           // Photon만: 지역 고르기·RegionMove
        FriendInvite = 1 << 1,           // Steam만: 친구 초대·오버레이
        MultiWindowSameAccount = 1 << 2, // Photon·Local: 한 PC 창 여러 개 시험
        ServerTimestamp = 1 << 3,        // 서버가 찍은 공용 시계가 있다(Photon) — 없으면 방장 기준 시계
        HostReclaim = 1 << 4,            // 방장이 아닌 사람도 스스로 방장이 될 수 있다(Photon SetMasterClient) — 정책상 자격자의 되찾기(§115 S5)
        ServerHeldState = 1 << 5,        // 공유 상태를 서버가 들고 있다(Photon) — 방장이 씬을 불러오는 중이어도 다른 사람의 값이 바로 퍼진다(Request1127 5부)
    }

    // 받는 쪽 — 지금의 ReceiverGroup/TargetActors를 하나로
    public readonly struct NetTarget : IEquatable<NetTarget>
    {
        public enum Kind : byte { Host, All, Others, Player }

        public readonly Kind To;
        public readonly PlayerId Player;

        private NetTarget(Kind to, PlayerId player)
        {
            To = to;
            Player = player;
        }

        public static readonly NetTarget Host = new NetTarget(Kind.Host, default);
        public static readonly NetTarget All = new NetTarget(Kind.All, default);
        public static readonly NetTarget Others = new NetTarget(Kind.Others, default);
        public static NetTarget Only(PlayerId player) => new NetTarget(Kind.Player, player);

        public bool Equals(NetTarget other) => To == other.To && Player == other.Player;
        public override bool Equals(object obj) => obj is NetTarget other && Equals(other);
        public override int GetHashCode() => ((int)To * 397) ^ Player.GetHashCode();
        public override string ToString() => To == Kind.Player ? "Player(" + Player + ")" : To.ToString();
    }

    // 받은 메시지의 출처. From은 전송 계층이 확인한 값이다(Photon: 서버가 찍은 Sender, Steam: Steam 인증 ID) — 위조 불가.
    public readonly struct MessageContext
    {
        public readonly PlayerId From;
        public readonly bool FromHost;
        public readonly bool IsLocal;
        public readonly byte Code; // 한 처리기가 여러 코드를 받을 때(예전 OnEvent의 switch 모양) 구분용

        public MessageContext(PlayerId from, bool fromHost, bool isLocal, byte code = 0)
        {
            From = from;
            FromHost = fromHost;
            IsLocal = isLocal;
            Code = code;
        }
    }

    // 감싸는 층이 스스로 쓰는 메시지 코드. 게임 코드(NetEventCodes)는 1~199, 감싸는 층은 200~255.
    public static class NetInternalCodes
    {
        public const byte FirstReserved = 200;
        public const byte StateSnapshot = 230;        // S2 방장 복제 상태: 전체
        public const byte StateDelta = 231;           // 바뀐 칸
        public const byte StateWriteRequest = 232;    // 클라이언트 → 방장 쓰기 요청
        public const byte StateSnapshotRequest = 233; // 전체 다시 보내 달라
        public const byte ClockPing = 240;  // S3 방장 기준 시계
        public const byte ClockPong = 241;
        public const byte HostHandoff = 242; // S5 방장 이전
        public const byte Voice = 243;       // S6 음성 조각(서버 음성 서비스가 없는 방식 — Steam, NetChannel.Voice)
        public const byte Probe = 250;       // 연결 확인(시험·검증용)

        public static bool IsReserved(byte code) => code >= FirstReserved;
    }
}
