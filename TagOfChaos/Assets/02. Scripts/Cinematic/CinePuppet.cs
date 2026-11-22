using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// §94 시네마틱 배우(Request1009Plan.md §94). 게임 코드·네트워크와 무관한 꼭두각시 — Animator에 시각을 직접 넣는 작은 PlayableGraph.
// 편집 화면에서도 동작한다(그래프를 손으로 Evaluate). 두 동작을 섞어(크로스페이드) 자세를 바꾼다.
[DisallowMultipleComponent]
public sealed class CinePuppet : MonoBehaviour
{
    private PlayableGraph graph;
    private AnimationMixerPlayable mixer;
    private AnimationClipPlayable playA, playB;
    private AnimationClip clipA, clipB;

    private void Ensure()
    {
        if (graph.IsValid()) return;
        Animator animator = GetComponentInChildren<Animator>();
        if (animator == null) animator = gameObject.AddComponent<Animator>();
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        graph = PlayableGraph.Create("Cine_" + name);
        graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        mixer = AnimationMixerPlayable.Create(graph, 2);
        AnimationPlayableOutput.Create(graph, "Cine", animator).SetSourcePlayable(mixer);
        clipA = clipB = null;
    }

    private void Bind(int input, ref AnimationClipPlayable p, ref AnimationClip current, AnimationClip clip)
    {
        if (current == clip && (clip == null || p.IsValid())) return;
        if (p.IsValid())
        {
            graph.Disconnect(mixer, input);
            p.Destroy();
        }
        current = clip;
        if (clip == null) return;
        p = AnimationClipPlayable.Create(graph, clip);
        p.SetApplyFootIK(false);
        graph.Connect(p, 0, mixer, input);
    }

    // from(tFrom) → to(tTo)를 w(0~1)만큼 섞은 자세. 시각은 부르는 쪽이 반복·속도를 계산해 넣는다.
    public void Pose(AnimationClip from, float tFrom, AnimationClip to, float tTo, float w)
    {
        Ensure();
        Bind(0, ref playA, ref clipA, from);
        Bind(1, ref playB, ref clipB, to);
        if (from != null) playA.SetTime(tFrom);
        if (to != null) playB.SetTime(tTo);
        mixer.SetInputWeight(0, from != null ? 1f - w : 0f);
        mixer.SetInputWeight(1, to != null ? w : 0f);
        graph.Evaluate(0f);
    }

    private void OnDisable()
    {
        if (graph.IsValid()) graph.Destroy();
        clipA = clipB = null;
    }

    private void OnDestroy() => OnDisable();
}
