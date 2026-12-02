using TagOfChaos.Networking;
using UnityEngine;

// Request1202 #6: 탈출 판의 음성 듣는 범위. 유령 = 판 중 사망(부서짐)·탈출(탈출한 스파이 포함)한 사람 — 채팅 보이기(ChatRules)와 같은 기준.
// 판 밖·결과 화면에서는 아무도 유령이 아니다(모두가 모두를 듣는다).
public sealed class EscapeVoiceAudience : VoiceAudienceBase
{
    public override bool IsGhost(int slot)
    {
        if (slot <= 0 || !ChatRules.RoundActive || !Net.Session.InRoom) return false;
        return ChatRules.IsOut(NetPlayer.Find(slot));
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Register() => VoiceAudience.Register(new EscapeVoiceAudience());
}
