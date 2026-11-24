using UnityEngine;

// 부서진 건물 자리 바닥 채우기(Request1009Plan.md §102). 빌더가 건물 아래에서 비웠던 바닥 타일 칸을 건물의 꺼진 자식(FloorPatch)으로 남겨 두고,
// 거대 괴물이 건물을 부숴 숨기는 그 순간(DestructionNet.SetBroken) 켠다 — 평소에는 꺼져 있어 건물 바닥과 겹쳐 깜빡이지 않는다.
// - 추상화: IBrokenGroundFill.Show(broken) 하나
// - 상속: BrokenGroundFill(렌더러 켜고 끄기) → TileFloorPatch(타일 조각)
// - 다형성: SetBroken은 종류를 모르고 Show만 부른다
// - 캡슐화: 어떤 칸을 채울지는 빌더만 안다(런타임은 칸 계산을 모른다)
public interface IBrokenGroundFill
{
    void Show(bool broken);
}

[DisallowMultipleComponent]
public abstract class BrokenGroundFill : MonoBehaviour, IBrokenGroundFill
{
    public const string ObjectName = "FloorPatch";   // DestructionRulesSO.KeepParts — 숨김 목록·경계 상자·조각 모델에서 빠진다

    [SerializeField] protected Renderer[] parts = new Renderer[0];

    public Renderer[] Parts => parts;
    public bool Shown { get; private set; }

    public virtual void Show(bool broken)
    {
        Shown = broken;
        foreach (Renderer r in parts) if (r != null) r.enabled = broken;
    }
}
