using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// §109 D1 조각 모델 미리 읽기. 예전에는 물체가 처음 맞을 때 읽기 시작해 최대 3초 기다렸다 — 느린 PC 빌드(멀티)에서는 3초 안에 못 읽어
// 조각 없이 먼지만 났다(에디터·오프라인은 에셋이 이미 메모리에 있어 바로 읽혀 문제가 안 보였다). 맵이 열리면 이 맵 것을 모두 읽기 시작한다.
public interface IPreloadStep
{
    string Label { get; }
    float Progress { get; }
    bool Done { get; }
    void Begin();
}

public sealed class FracturePreloadStep : IPreloadStep
{
    private readonly List<string> names = new List<string>();

    public FracturePreloadStep(IEnumerable<DestructibleUnit> units)
    {
        foreach (DestructibleUnit u in units)
            if (u != null && !string.IsNullOrEmpty(u.FractureName) && !names.Contains(u.FractureName)) names.Add(u.FractureName);
    }

    public string Label => "Fracture";
    public int Count => names.Count;

    public void Begin()
    {
        foreach (string n in names) FracturedModels.Request(n);
    }

    public float Progress
    {
        get
        {
            if (names.Count == 0) return 1f;
            int done = 0;
            foreach (string n in names) { FracturedModels.GetSet(n, out bool loading); if (!loading) done++; }
            return (float)done / names.Count;
        }
    }

    public bool Done => Progress >= 1f;
}

// DestructionNet이 맵을 읽은 뒤 붙인다: 읽기 시작 + 다 읽으면 로그 한 줄(멀티 시험 로그로 확인).
public static class FracturePreloader
{
    public static void Run(MonoBehaviour host, IEnumerable<DestructibleUnit> units)
    {
        var step = new FracturePreloadStep(units);
        step.Begin();
        host.StartCoroutine(Report(step));
    }

    private static IEnumerator Report(FracturePreloadStep step)
    {
        float start = Time.realtimeSinceStartup;
        while (!step.Done && Time.realtimeSinceStartup - start < 120f) yield return null;
        Debug.Log($"[Destruction] Fracture models preloaded {Mathf.RoundToInt(step.Progress * step.Count)}/{step.Count} in {Time.realtimeSinceStartup - start:F1}s.");
    }
}

// §109 D2 거리 판정용 카메라 위치: Camera.main이 없는 순간(관전·1인칭 전환)에 "멀다"로 보아 조각 없이 먼지만 나던 것을 막는다.
public interface ICameraSource
{
    bool TryGetPosition(out Vector3 position);
}

public sealed class MainOrLastCamera : ICameraSource
{
    private Vector3 last;
    private bool has;

    public bool TryGetPosition(out Vector3 position)
    {
        Camera c = Camera.main;
        if (c != null) { last = c.transform.position; has = true; }
        else if (!has)
        {
            AudioListener l = Object.FindAnyObjectByType<AudioListener>();
            if (l != null) { last = l.transform.position; has = true; }
        }
        position = last;
        return has;
    }
}

// §109 D3 물체 목록 지문: PC마다 목록(번호)이 다르면 엉뚱한 물체가 부서진다 — 로그로 비교한다.
public static class CatalogFingerprint
{
    public static string Of(IEnumerable<DestructibleUnit> units)
    {
        unchecked
        {
            uint h = 2166136261;
            foreach (DestructibleUnit u in units)
            {
                string key = (u.Root != null ? u.Root.name : "?") + "#" + (int)u.Grade;
                foreach (char ch in key) { h ^= ch; h *= 16777619; }
            }
            return h.ToString("x8");
        }
    }
}
