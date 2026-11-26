using System;
using System.Collections.Generic;

namespace TagOfChaos.Networking
{
    // 누가 방에 있나·누가 방장인가(§115.4.2)
    public interface INetSession
    {
        bool InRoom { get; }
        PlayerId Local { get; }
        PlayerId Host { get; }
        bool IsHost { get; }
        IReadOnlyList<PlayerId> Players { get; }
        NetCapabilities Capabilities { get; }

        event Action<PlayerId> PlayerJoined;
        event Action<PlayerId> PlayerLeft;
        event Action<PlayerId, PlayerId> HostChanged; // (이전, 새)

        // 방장만 성공한다(Photon: SetMasterClient, Steam: SetLobbyOwner)
        bool RequestHostTransfer(PlayerId to);

        // 내가 방장이 된다(Capabilities.HostReclaim일 때만 — Photon). 정책상 자격자가 방장을 되찾을 때(§115 S5)
        bool ClaimHost();

        // 다른 사람의 표시 이름(Photon: NickName, Steam: 친구 이름) — §115 S7 플레이어 목록 정리
        string NicknameOf(PlayerId player);

        // 방이 바뀌어도 같은 사람이면 같은 값(이 PC에 사람별 설정 저장 — Photon: UserId/닉네임, Steam: Steam ID)
        string UserIdOf(PlayerId player);

        // 혼자 시험하는 방(Photon 오프라인 모드). 다른 방식은 false.
        bool IsOffline { get; }

        // 방장이 응답 없는 사람을 끊는다(Photon CloseConnection). 못 하는 방식은 false — 강퇴 알림으로 스스로 나가게 한다.
        bool ForceDisconnect(PlayerId player);

        // 상태·요청에 들어가는 짧은 정수 번호(§115.4.1 PlayerSlot). Photon은 ActorNumber 그대로라 상태 형식이 안 바뀐다.
        int ToSlot(PlayerId player);
        PlayerId FromSlot(int slot);
    }
}
