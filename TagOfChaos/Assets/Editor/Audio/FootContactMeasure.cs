using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// 동작 클립에서 발이 땅에 닿는 순간을 잰다(Plan.md/FootstepPlan.md). FootGaits 값을 정하고 FootstepTests가 다시 잰다.
// 판정: 발 높이(캐릭터 루트 기준)의 10·90% 분위수 사이에서 70% 위로 들렸다가 30% 아래로 내려오는 순간 = 한 걸음.
// 분위수를 쓰는 까닭: 클립 이음매에서 한 번 튀는 높이(거대 괴물 뒤 왼발)가 기준을 흔들지 않게.
public static class FootContactMeasure
{
    public const string CookiePrefab = "Assets/04. Prefabs/Resources/HideOrSeekPlayer.prefab";
    public const string MonsterPrefab = "Assets/04. Prefabs/Resources/MonsterPlayer.prefab";
    public const string CookieController = "Assets/Animation/PlayerAnimator.controller";
    public const string MonsterController = "Assets/Animation/MonsterAnimator.controller";
    public const string GiantSettingsPath = "Assets/Resources/Escape/GiantSettings.asset";
    public const string WitchModel = "Assets/09. Environment/Witch/WITCH_Scarecrow.fbx";
    public const string WitchController = "Assets/09. Environment/Witch/WitchAnimator.controller";
    private const float UpBand = 0.7f, DownBand = 0.3f;

    // 걸음 박자마다 잴 모델·클립.
    public static bool TrySource(FootGait gait, out GameObject source, out AnimationClip clip)
    {
        source = null;
        clip = null;
        if (gait == FootGaits.CookieRun) { source = AssetDatabase.LoadAssetAtPath<GameObject>(CookiePrefab); clip = StateClip(CookieController, gait.StateName); }
        else if (gait == FootGaits.MonsterWalk) { source = AssetDatabase.LoadAssetAtPath<GameObject>(MonsterPrefab); clip = StateClip(MonsterController, gait.StateName); }
        else if (gait == FootGaits.WitchWalk) { source = AssetDatabase.LoadAssetAtPath<GameObject>(WitchModel); clip = StateClip(WitchController, gait.StateName); }
        else if (gait == FootGaits.GiantWalk)
        {
            var settings = AssetDatabase.LoadAssetAtPath<GiantSettingsSO>(GiantSettingsPath);
            if (settings != null) { source = settings.Model; clip = settings.WalkClip; }
        }
        return source != null && clip != null;
    }

    // 컨트롤러 Base Layer에서 그 상태의 클립.
    public static AnimationClip StateClip(string controllerPath, string stateName)
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (controller == null || controller.layers.Length == 0) return null;
        foreach (ChildAnimatorState s in controller.layers[0].stateMachine.states)
            if (s.state.name == stateName) return s.state.motion as AnimationClip;
        return null;
    }

    // 발마다 닿는 진행도(0~1) 목록.
    public static List<float>[] Measure(GameObject source, AnimationClip clip, string[] feet, int samplesPerSecond = 120)
    {
        int n = Mathf.Max(240, Mathf.CeilToInt(clip.length * samplesPerSecond));
        var holder = new GameObject("FootContactMeasure") { hideFlags = HideFlags.HideAndDontSave };
        holder.SetActive(false); // 복제한 프리팹의 Awake가 돌지 않게
        var heights = new float[feet.Length][];
        for (int i = 0; i < feet.Length; i++) heights[i] = new float[n];
        bool wasAnimating = AnimationMode.InAnimationMode();
        try
        {
            GameObject go = Object.Instantiate(source, holder.transform);
            var bones = new Transform[feet.Length];
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
            {
                int i = System.Array.IndexOf(feet, t.name);
                if (i >= 0 && bones[i] == null) bones[i] = t;
            }
            if (!wasAnimating) AnimationMode.StartAnimationMode();
            for (int k = 0; k < n; k++)
            {
                AnimationMode.BeginSampling();
                AnimationMode.SampleAnimationClip(go, clip, clip.length * k / n);
                AnimationMode.EndSampling();
                for (int i = 0; i < feet.Length; i++)
                    heights[i][k] = bones[i] != null ? go.transform.InverseTransformPoint(bones[i].position).y : 0f;
            }
        }
        finally
        {
            if (!wasAnimating) AnimationMode.StopAnimationMode();
            Object.DestroyImmediate(holder);
        }
        var result = new List<float>[feet.Length];
        for (int i = 0; i < feet.Length; i++) result[i] = Contacts(heights[i]);
        return result;
    }

    // 한 바퀴를 고르게 나눈 발 높이 → 닿는 진행도(0~1). 반복 동작이라 한 바퀴를 두 번 돌아 처음 걸음도 놓치지 않는다.
    public static List<float> Contacts(float[] h)
    {
        int n = h.Length;
        var sorted = (float[])h.Clone();
        System.Array.Sort(sorted);
        float p10 = sorted[n / 10], p90 = sorted[n * 9 / 10];
        float up = p10 + (p90 - p10) * UpBand, down = p10 + (p90 - p10) * DownBand;
        var contacts = new List<float>();
        bool lifted = false;
        for (int pass = 0; pass < 2; pass++)
            for (int k = 0; k < n; k++)
            {
                if (h[k] > up) lifted = true;
                else if (lifted && h[k] < down)
                {
                    lifted = false;
                    if (pass == 1) contacts.Add((float)k / n);
                }
            }
        return contacts;
    }

    // 닿는 진행도들 → 한 걸음 안의 박자(0~1). 원형 평균(0과 1 사이를 넘나드는 값도 맞게).
    public static float Phase(List<float> contacts, int stepsPerLoop)
    {
        double s = 0, c = 0;
        foreach (float x in contacts)
        {
            double a = 2 * Mathf.PI * Frac(x * stepsPerLoop);
            s += System.Math.Sin(a);
            c += System.Math.Cos(a);
        }
        return contacts.Count == 0 ? -1f : Frac((float)(System.Math.Atan2(s, c) / (2 * Mathf.PI)));
    }

    // 박자 차이(-0.5~0.5).
    public static float PhaseDelta(float a, float b) => Frac(a - b + 0.5f) - 0.5f;

    private static float Frac(float x) => x - Mathf.Floor(x);

    [MenuItem("Tools/TagOfChaos/Audio/Measure Foot Contacts")]
    private static void MenuMeasure()
    {
        var sb = new StringBuilder("[FootContacts] measured phases vs FootGaits\n");
        foreach (FootGait gait in new[] { FootGaits.CookieRun, FootGaits.MonsterWalk, FootGaits.WitchWalk, FootGaits.GiantWalk })
        {
            if (!TrySource(gait, out GameObject source, out AnimationClip clip)) { sb.Append("  (missing model or clip) ").Append(gait.StateName).Append('\n'); continue; }
            List<float>[] contacts = Measure(source, clip, gait.Feet);
            sb.Append("  ").Append(clip.name).Append(' ').Append(clip.length.ToString("F3")).Append("s, steps per loop ").Append(gait.StepsPerLoop).Append('\n');
            for (int i = 0; i < gait.Feet.Length; i++)
                sb.Append("    ").Append(gait.Feet[i]).Append(": measured ").Append(Phase(contacts[i], gait.StepsPerLoop).ToString("F3"))
                  .Append(" (").Append(contacts[i].Count).Append(" contacts) / table ").Append(gait.Phases[i].ToString("F3")).Append('\n');
        }
        Debug.Log(sb.ToString());
    }
}
