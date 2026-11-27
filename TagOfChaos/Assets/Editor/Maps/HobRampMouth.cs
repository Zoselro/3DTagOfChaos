using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 하늘 섬 나선 경사로가 본섬에 닿는 입구의 보이지 않는 울타리를 연다(Request1127 6부 G6). §100.14에 나중에 더한 버터 섬(Ramp_S)은 본섬
// 둘레 울타리 충돌(Map/Rim/Colliders)에 입구 틈이 없어, 경사로를 내려와 본섬으로 들어서는 곳이 아무것도 없는데 막혔다(2026-11-27 실측:
// COL_Fence_173·174가 경사로 가운데에서 1~1.5 m). 경사로 폭 안에 있는 울타리 충돌만 끈다(지우지 않음 — 이름 뒤 표시). 양옆 채움 벽은 그대로.
public static class HobRampMouth
{
    public const float HalfWidth = 2f;    // 경사로 걷는 폭의 절반(양옆 채움 벽은 ±2.5 m)
    public const float Reach = 10f;       // 경사로 아래 끝에서 본섬 쪽으로 이만큼
    public const string Mark = "_RampMouthOpen";

    // 순수 판단(시험용): 경사로 아래 끝(bottom)·내려가는 방향(dir, 수평 단위)에서 본 점 p가 입구 안인가
    public static bool InMouth(Vector3 bottom, Vector3 dir, Vector3 p)
    {
        Vector3 d = p - bottom;
        d.y = 0f;
        float along = Vector3.Dot(d, dir);
        float lateral = Vector3.Dot(d, Vector3.Cross(Vector3.up, dir));
        return along >= -1f && along <= Reach && Mathf.Abs(lateral) < HalfWidth;
    }

    // 충돌체 경계(바닥 네 모서리)가 입구 통로(폭 ±HalfWidth, 길이 −1~Reach)와 겹치는가 — 가운데만 보면 끝이 통로에 걸친 울타리를 놓쳤다
    public static bool OverlapsMouth(Vector3 bottom, Vector3 dir, Bounds b)
    {
        Vector3 side = Vector3.Cross(Vector3.up, dir);
        float minA = float.MaxValue, maxA = float.MinValue, minL = float.MaxValue, maxL = float.MinValue;
        for (int i = 0; i < 4; i++)
        {
            var corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, 0f, (i & 2) == 0 ? b.min.z : b.max.z);
            Vector3 d = corner - new Vector3(bottom.x, 0f, bottom.z);
            float a = Vector3.Dot(d, dir), l = Vector3.Dot(d, side);
            minA = Mathf.Min(minA, a); maxA = Mathf.Max(maxA, a); minL = Mathf.Min(minL, l); maxL = Mathf.Max(maxL, l);
        }
        return maxA >= -1f && minA <= Reach && maxL > -HalfWidth && minL < HalfWidth;
    }

    public static bool IsRimBlocker(string name) =>
        (name.StartsWith("COL_Fence_") || name.StartsWith("COL_RimSeal")) && !name.EndsWith(Mark);

    [MenuItem("Tools/TagOfChaos/Maps/Heaven Of Bakery/Request1127 Open Ramp Mouths")]
    public static void Menu() => Debug.Log(Open(SceneManager.GetActiveScene()));

    public static string Open(Scene scene)
    {
        var colliders = new List<Collider>();
        foreach (GameObject g in scene.GetRootGameObjects()) colliders.AddRange(g.GetComponentsInChildren<Collider>(true));
        var report = new List<string>();
        foreach (IRampSource src in GiantRampLinks.Sources)
            foreach (RampShape shape in src.Find(scene))
            {
                if (shape.Mid == null || shape.Mid.Count < 2) continue;
                Vector3 bottom = shape.Mid[0];
                Vector3 dir = bottom - shape.Mid[1];
                dir.y = 0f;
                dir.Normalize();
                int opened = 0;
                foreach (Collider c in colliders)
                {
                    if (c == null || !c.enabled || !IsRimBlocker(c.name)) continue;
                    Vector3 center = c.bounds.center;
                    if (Mathf.Abs(center.y - bottom.y) > 4f || !OverlapsMouth(bottom, dir, c.bounds)) continue;
                    c.enabled = false;
                    c.gameObject.name += Mark;
                    opened++;
                }
                report.Add($"{shape.Name} {opened}");
            }
        EditorSceneManager.MarkSceneDirty(scene);
        return "[RampMouth] opened " + string.Join(", ", report);
    }
}
