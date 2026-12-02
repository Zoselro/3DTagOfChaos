using System.Collections.Generic;
using UnityEngine;

// §110 R 아이템이 1분 뒤 상자로 돌아갈 때, 떨어져 있던 자리에 작은 연기(모든 화면, 알림·소리 없음).
// 상태가 바뀔 때마다 직전 상태의 바닥 아이템과 비교한다(캡슐화 — EscapeManager는 Observe만 부른다):
//   바닥 → 상자 안, 또는 바닥 → 멀리 떨어진 다른 상자 위(상자가 모자랄 때) = 돌아감. 바닥 → 손(주움)은 연기 없음.
public sealed class ItemReturnFx
{
    public const float MovedFar = 1.5f;
    private readonly Dictionary<int, Vector3> lastGround = new Dictionary<int, Vector3>();
    private bool primed;

    // 순수 판정(시험): 이전에 바닥이던 아이템이 지금 이 상태면 "돌아감"인가
    public static bool Returned(Vector3 before, in EscapeState.Item now) =>
        now.Loc == ItemLocation.Chest || (now.Loc == ItemLocation.Ground && Flat(now.Pos - before).sqrMagnitude > MovedFar * MovedFar);   // 쌓임이 내려오는 것(위아래)은 연기 없음

    private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

    public void Observe(IEscapeStateView s)
    {
        if (s == null) return;
        if (primed)
            foreach (KeyValuePair<int, Vector3> kv in lastGround)
                if (kv.Key < s.Items.Count && Returned(kv.Value, s.Items[kv.Key])) Puff(kv.Value);
        lastGround.Clear();
        for (int i = 0; i < s.Items.Count; i++)
            if (s.Items[i].Loc == ItemLocation.Ground) lastGround[i] = s.Items[i].Pos;
        primed = true;   // 처음 받은 상태(늦게 들어옴)에서는 연기 없음
    }

    public static void Puff(Vector3 at)
    {
        ParticleSystem p = EscapeVisuals.CreateParticles("ItemReturnPuff", null, new EscapeVisuals.ParticleStyle
        {
            Lifetime = new Vector2(0.5f, 0.8f), Speed = new Vector2(0.4f, 1.2f), Size = new Vector2(0.25f, 0.45f),
            Color = new Color(1f, 1f, 1f, 0.75f), MaxParticles = 16, EmissionOff = true,
            Shape = ParticleSystemShapeType.Sphere, Radius = 0.2f,
            GrowTo = 1.8f, FadeFrom = Color.white, FadeTo = new Color(0.9f, 0.9f, 0.95f), AlphaFrom = 0.75f, Once = true,
        });
        p.transform.position = at + Vector3.up * 0.3f;
        p.Emit(12);
        Object.Destroy(p.gameObject, 1.2f);
    }
}
