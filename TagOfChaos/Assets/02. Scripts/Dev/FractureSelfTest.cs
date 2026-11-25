using System.Collections;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// §109 D 진단: 빌드 안에서 조각 애니메이션이 실제로 움직이는지 잰다(에디터에서는 되는데 빌드·멀티에서 조각이 제자리에 서 있던 문제).
// 시험용 빌드에서만 쓴다: 조각 모델 하나를 두 방법으로 틀어 보고, 조각이 처음 자리에서 얼마나 움직였는지 로그로 남기고 끝낸다.
public class FractureSelfTest : MonoBehaviour
{
    public string setName = "CHO_Shed";

    private IEnumerator Start()
    {
        var set = Resources.Load<FracturedModelSO>(FracturedModelSO.ResourceFolder + setName);
        if (set == null || set.Model == null) { Debug.Log("[FractureSelfTest] no set " + setName); Application.Quit(2); yield break; }
        AnimationClip clip = set.ClipFor(Vector3.forward);
        Debug.Log($"[FractureSelfTest] set={setName} clip={(clip != null ? clip.name : "null")} len={(clip != null ? clip.length : 0f):F2} legacy={(clip != null && clip.legacy)}");

        // A: 지금 방식 — AnimationClip.SampleAnimation
        GameObject a = Instantiate(set.Model);
        float movedA = Moved(a, () => clip.SampleAnimation(a, clip.length * 0.6f));
        Debug.Log($"[FractureSelfTest] SampleAnimation: max part moved {movedA:F3} m");

        // B: Playable(Animator + AnimationClipPlayable, 손으로 Evaluate)
        GameObject b = Instantiate(set.Model);
        var animator = b.GetComponent<Animator>(); if (animator == null) animator = b.AddComponent<Animator>();
        var graph = PlayableGraph.Create("FractureSelfTest");
        graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        var output = AnimationPlayableOutput.Create(graph, "out", animator);
        var playable = AnimationClipPlayable.Create(graph, clip);
        output.SetSourcePlayable(playable);
        float movedB = Moved(b, () => { playable.SetTime(clip.length * 0.6f); graph.Evaluate(); });
        graph.Destroy();
        Debug.Log($"[FractureSelfTest] Playable: max part moved {movedB:F3} m");
        Debug.Log("[FractureSelfTest] done");
        yield return null;
        Application.Quit(0);
    }

    private static float Moved(GameObject root, System.Action sample)
    {
        var parts = root.GetComponentsInChildren<Renderer>();
        var before = new Vector3[parts.Length];
        for (int i = 0; i < parts.Length; i++) before[i] = parts[i].transform.position;
        sample();
        float max = 0f;
        for (int i = 0; i < parts.Length; i++) max = Mathf.Max(max, (parts[i].transform.position - before[i]).magnitude);
        return max;
    }
}
