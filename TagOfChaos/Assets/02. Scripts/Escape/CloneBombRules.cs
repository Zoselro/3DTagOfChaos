using UnityEngine;

// Request1202 P1 #15 분신술 폭탄: 던지지 않고 그 자리에서 쓰면 쓴 사람 모습의 분신 AI(Decoy.Clone) 3마리가 생겨 서로 다른 방향으로 흩어진다.
// 방장 판정은 EscapeAuthority.SpawnClones, 흩어질 방향은 분신의 처음 Yaw(120°씩 + 무작위 회전)로 상태에 실린다 — 경로는 AI 두뇌(DecoyBrain)가 정한다.
public static class CloneBombRules
{
    public const int Count = 3;
    public const float UseReach = 4f;          // 요청 자리가 방장이 아는 쓴 사람 위치에서 이만큼 안
    public const float ScatterDistance = 18f;  // 흩어질 목표 거리(두뇌가 처음 경로를 정할 때 쓴다)

    public static float ScatterYaw(float baseYaw, int k) => Mathf.Repeat(baseYaw + k * (360f / Count), 360f);

    // 흩어질 목표점(수평, 높이는 출발점 그대로 — 두뇌가 NavMesh에 맞춘다)
    public static Vector3 ScatterPoint(Vector3 from, float yaw) => from + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * ScatterDistance;

    // 순수 판정(시험): 뛰는 중인 쿠키·스파이 · 쓴 사람 가까이 · 아직 AI가 맵에 있는 때(탈출구가 열렸거나 마녀 시간이면 AI는 모두 사라진 뒤)
    public static bool Accepted(bool activeCookie, bool near, bool exitsOpen, bool witchTime) => activeCookie && near && !exitsOpen && !witchTime;
}
