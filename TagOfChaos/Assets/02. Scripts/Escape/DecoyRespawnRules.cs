using System.Collections.Generic;
using UnityEngine;

// Request1202 P1 #14: 잡힌 AI는 지우지 않고 "사라진" 상태로 남았다가 10초 뒤 다시 나타난다. 시각은 모두 CaughtAt에서 나온다(상태 칸을 더하지 않는다).
// 흐름: 잡힘(CaughtAt) → 잡는 동작(DecoyCatchSeconds, 바주카는 CaughtAt을 그만큼 앞당겨 바로) → 사라짐 → RespawnDelaySeconds 뒤
// 방장이 같은 주인의 AI를 새 번호로 사람에게서 먼 자리에 다시 깐다(화면은 옛 번호를 지우고 새 번호를 만든다 — 잡힘 연출이 남지 않는다).
// 분신(Decoy.Clone, #15)은 되살아나지 않고 사라지는 순간 지운다.
public static class DecoyRespawnRules
{
    public const float RespawnDelaySeconds = 10f;
    public const float AvoidPeopleRadius = 15f;   // 되살아나는 자리는 아는 사람 위치(괴물 포함)에서 이만큼 떨어진 곳을 먼저 찾는다
    public const int PlaceAttempts = 12;          // 맵 무작위 지점 시도(각각 NavMesh 경로 검사가 들어가므로 작게)

    public static double GoneAt(in EscapeState.Decoy d) => d.CaughtAt + EscapeAuthority.DecoyCatchSeconds;
    public static double RespawnAt(in EscapeState.Decoy d) => GoneAt(d) + RespawnDelaySeconds;

    // 잡는 동작이 끝나 보이지 않는 동안(되살아나면 기록이 새 번호로 바뀌므로 그 뒤는 따로 없다)
    public static bool IsGone(in EscapeState.Decoy d, double now) => d.Caught && now >= GoneAt(d);
    // 보통 AI: 되살아날 때가 됐다
    public static bool RespawnDue(in EscapeState.Decoy d, double now) => d.Caught && !d.Clone && now >= RespawnAt(d);
    // 분신: 사라지는 순간 지운다(예전 모든 AI와 같다)
    public static bool RemoveDue(in EscapeState.Decoy d, double now) => d.Caught && d.Clone && IsGone(d, now);

    // 되살아난 기록: 같은 주인, 새 번호·자리·방향. 잡힘·녹음기(VoiceAt·Seed)는 비운다.
    public static EscapeState.Decoy Respawned(in EscapeState.Decoy d, int newId, Vector3 at, float yaw) =>
        new EscapeState.Decoy { Id = newId, Owner = d.Owner, Pos = at, Yaw = yaw };

    // 수평 거리로 모든 사람에게서 radius 넘게 떨어졌는지
    public static bool FarFromAll(Vector3 point, IEnumerable<Vector3> people, float radius)
    {
        if (people == null) return true;
        float r2 = radius * radius;
        foreach (Vector3 p in people)
        {
            float dx = p.x - point.x, dz = p.z - point.z;
            if (dx * dx + dz * dz < r2) return false;
        }
        return true;
    }
}
