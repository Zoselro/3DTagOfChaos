using TagOfChaos.Networking;
using UnityEngine;

// 공유 상태 쓰기 권한(Request1009Plan.md §115 S2). NetKeys.Scopes 표가 그대로 규칙이다:
// 방 키는 방장만, 플레이어 키는 Writer.Master면 방장만·그 밖(Writer.Self·표에 없는 화면용 키)은 본인만. 방장 복제 저장소(Steam·Local)가 받은 쓰기 요청을 이걸로 거른다.
// Photon 방식은 서버가 누구의 쓰기든 받으므로 RoomPropertyGuard가 되돌린다(같은 표를 쓴다).
public sealed class NetKeysWritePolicy : IStateWritePolicy
{
    public bool CanWriteRoom(PlayerId writer, PlayerId host, string key) => writer.IsValid && writer == host;

    public bool CanWritePlayer(PlayerId writer, PlayerId host, PlayerId target, string key)
    {
        if (!writer.IsValid) return false;
        // 방장 키(HitCount·DeathCause 등)는 방장만. 그 밖의 플레이어 키(본인 키와 표에 없는 화면용 키 — 조준·로비 도구)는 본인만.
        if (NetKeys.IsMasterKey(key, NetKeys.Target.Player)) return writer == host;
        return writer == target;
    }

    // Play 시작 때 한 번 꽂는다(감싸는 층이 백엔드를 고른 뒤)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install() => Net.State.Policy = new NetKeysWritePolicy();
}
