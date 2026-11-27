using System.Collections.Generic;

namespace TagOfChaos.Networking
{
    // 서버 없는 로비의 최소 동작(Request1127 K2, 의존성 역전). ID는 모두 ulong — 감싸는 층 공통은 Steam 타입을 모른다.
    // 실제 = SteamworksLobbyApi(Net.Steam), 시험 = 가짜(LobbyRulesTests.FakeLobbyApi).
    public interface ILobbyApi
    {
        ulong Local { get; }
        ulong OwnerOf(ulong lobby);                        // 0 = 모름
        void ReadMembers(ulong lobby, List<ulong> into);   // 재사용 버퍼에 채운다(매번 새 목록을 만들지 않는다)
        string GetData(ulong lobby, string key);
        bool SetData(ulong lobby, string key, string value);
        void RequestData(ulong lobby);                     // 사본을 서버에서 다시 받아 달라
        void Leave(ulong lobby);
    }
}
