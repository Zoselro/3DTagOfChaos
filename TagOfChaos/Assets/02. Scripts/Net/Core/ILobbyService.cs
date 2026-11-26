using System;
using System.Collections.Generic;

namespace TagOfChaos.Networking
{
    // 방 찾기·만들기·로비 표시 데이터(§115.4.2). 작고 드물게 바뀌는 값만 — 게임 상태는 메시지·상태 저장소(S2)로 보낸다.
    public interface ILobbyService
    {
        bool IsConnected { get; }
        void Connect();

        // 다른 사람에게 보이는 이름(Photon: NickName, Steam: 프로필 이름 — Steam은 바꿀 수 없어 쓰기는 무시)
        string Nickname { get; set; }
        void CreateRoom(RoomSpec spec);
        void JoinRoom(string roomKey);
        void QuickJoin();
        void LeaveRoom();

        // 방장만. 방 목록에 보이는 값(방 이름·맵·인원·net·proto)
        void SetLobbyValue(string key, string value);
        string GetLobbyValue(string key);

        // 지금 방(§115 S7 — 예전 PhotonNetwork.CurrentRoom). 쓰기는 방장만 효과가 있다.
        string RoomName { get; }
        int RoomMaxPlayers { get; set; }
        bool RoomOpen { get; set; }     // 새로 들어올 수 있나(판 도중 닫는다)
        bool RoomVisible { get; set; }  // 방 목록에 보이나

        event Action<IReadOnlyList<RoomListing>> RoomListUpdated;
        event Action Joined;
        event Action<LobbyFailure, string> JoinFailed;
        event Action Left;
    }

    // 로비 실패 종류(안내 문구를 다르게 보여 주기 위해)
    public enum LobbyFailure : byte
    {
        CreateFailed = 0,     // 같은 이름의 방이 있음 등
        JoinFailed = 1,       // 꽉 참·이미 시작함 등
        NoRoomAvailable = 2,  // 빠른 입장할 방이 없음
    }

    // 방 만들기 설정. Values는 방 목록에 함께 보이는 값이다.
    public sealed class RoomSpec
    {
        public const string NetKey = "net";
        public const string ProtocolKey = "proto";

        public string Name;
        public int MaxPlayers = 10;
        public bool IsVisible = true;
        public bool IsOpen = true;
        public readonly Dictionary<string, string> Values = new Dictionary<string, string>();

        // 방을 만드는 순간 공유 상태(Net.State)에 넣을 게임 값(예: 스파이 수). 방 목록에는 보이지 않는다.
        public readonly NetProps InitialState = new NetProps();
    }

    // 방 목록 한 줄
    public readonly struct RoomListing
    {
        public readonly string Key;
        public readonly string Name;
        public readonly int PlayerCount;
        public readonly int MaxPlayers;
        public readonly bool IsOpen;
        public readonly string NetMode;

        public RoomListing(string key, string name, int playerCount, int maxPlayers, bool isOpen, string netMode)
        {
            Key = key;
            Name = name;
            PlayerCount = playerCount;
            MaxPlayers = maxPlayers;
            IsOpen = isOpen;
            NetMode = netMode;
        }
    }
}
