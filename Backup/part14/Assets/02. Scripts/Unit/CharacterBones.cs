using UnityEngine;

// 캐릭터 손 뼈(Request1127 9부). 캐릭터 모델 교체(CharacterModelSwap)는 아바타를 바꾸고 Rebind한다 — 아바타가 바뀌면 뼈를 다시 찾는다.
// 매 프레임 불러도 아바타 참조 비교 한 번(HeldItemPresenter.RefreshBones와 같은 규칙). 순수 C#(MonoBehaviour 아님).
public sealed class CharacterBones
{
    private readonly Animator animator;
    private Avatar seen;
    private bool looked;

    public CharacterBones(Animator animator) { this.animator = animator; }

    public Transform RightHand { get; private set; }
    public Transform RightForearm { get; private set; }
    public int Version { get; private set; } // 뼈를 다시 찾을 때마다 +1(시험·로그용)

    // 처음 부를 때, 그리고 아바타가 바뀌었을 때 뼈를 다시 찾고 true
    public bool Refresh()
    {
        if (animator == null) return false;
        if (looked && animator.avatar == seen) return false;
        looked = true;
        seen = animator.avatar;
        bool human = animator.isHuman;
        RightHand = human ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
        RightForearm = human ? animator.GetBoneTransform(HumanBodyBones.RightLowerArm) : null;
        Version++;
        return true;
    }

    // 따라갈 수 있는 손인가(꺼진 쿠키 뼈대·지워진 모델의 손은 아니다)
    public bool Usable => RightHand != null && RightForearm != null && RightHand.gameObject.activeInHierarchy;
}
