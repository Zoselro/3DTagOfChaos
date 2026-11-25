using UnityEngine;

// §109 K 업힌 쿠키가 A/D를 누를 때마다 버둥거리는 동작(Blender: Carried_StruggleL/R, 0.35초). 판정(빠져나가기)은 HideOrSeekPlayer.TickStruggle 그대로 —
// 이것은 보여 주기만 한다. Animator 덮어쓰기 레이어 "Struggle"(Request109AnimSetup)의 무게를 올려 한 번 재생하고 끝나면 내린다.
public interface IStrugglePresenter
{
    void Play(int side); // -1 = 왼쪽(A), +1 = 오른쪽(D)
}

public class StruggleFx : MonoBehaviour, IStrugglePresenter
{
    public const string LayerName = "Struggle", LeftState = "StruggleL", RightState = "StruggleR";
    public const float Seconds = 0.35f, FadeIn = 0.05f, FadeOut = 0.08f;

    private Animator animator;
    private int layer = -2;
    private float startedAt = -10f;

    public static StruggleFx On(GameObject target) => target.TryGetComponent(out StruggleFx fx) ? fx : target.AddComponent<StruggleFx>();

    // 시작 뒤 t초의 레이어 무게(순수 — 시험)
    public static float WeightAt(float t)
    {
        if (t < 0f || t > Seconds + FadeOut) return 0f;
        if (t < FadeIn) return t / FadeIn;
        if (t <= Seconds) return 1f;
        return 1f - (t - Seconds) / FadeOut;
    }

    public void Play(int side)
    {
        if (!FindLayer()) return;
        animator.Play(side < 0 ? LeftState : RightState, layer, 0f);
        startedAt = Time.time;
    }

    private bool FindLayer()
    {
        if (layer >= 0 && animator != null) return true;
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator == null || animator.runtimeAnimatorController == null) return false;
        layer = animator.GetLayerIndex(LayerName);
        return layer >= 0;
    }

    private void Update()
    {
        if (layer < 0 || animator == null) return;
        float t = Time.time - startedAt;
        float w = WeightAt(t);
        if (!Mathf.Approximately(animator.GetLayerWeight(layer), w)) animator.SetLayerWeight(layer, w);
    }
}
