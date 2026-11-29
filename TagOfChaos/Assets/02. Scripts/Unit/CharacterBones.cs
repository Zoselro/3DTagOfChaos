using UnityEngine;

// 캐릭터 뼈(Request1127 9부 → 14부 Q9). 캐릭터 모델 교체(CharacterModelSwap)는 아바타를 바꾸고 Rebind한다 — 아바타가 바뀌면 뼈를 다시 찾는다.
// 손에 든 물건(HeldItemPresenter)·대기실 녹음기(LobbyRecorder)가 각자 뼈를 다시 찾던 것을 여기 한 곳으로 모았다(캡슐화).
// 매 프레임 불러도 아바타 참조 비교 한 번. 뼈가 바뀌면 Changed를 알린다(구독하는 쪽은 잰 값만 버린다). 순수 C#(MonoBehaviour 아님).
public sealed class CharacterBones
{
    private readonly Animator animator;
    private Avatar seen;
    private bool looked;

    public CharacterBones(Animator animator) { this.animator = animator; }

    public Transform RightHand { get; private set; }
    public Transform LeftHand { get; private set; }
    public Transform RightForearm { get; private set; }
    public Transform LeftForearm { get; private set; }
    public Transform RightUpperArm { get; private set; }
    public Transform LeftUpperArm { get; private set; }
    public Transform Head { get; private set; }
    public int Version { get; private set; } // 뼈를 다시 찾을 때마다 +1(시험·로그용)

    // 뼈를 다시 찾은 뒤(처음 포함) 한 번
    public event System.Action Changed;

    // 처음 부를 때, 그리고 아바타가 바뀌었을 때 뼈를 다시 찾고 true
    public bool Refresh()
    {
        if (animator == null) return false;
        if (looked && animator.avatar == seen) return false;
        looked = true;
        seen = animator.avatar;
        bool human = animator.isHuman;
        RightHand = Bone(human, HumanBodyBones.RightHand);
        LeftHand = Bone(human, HumanBodyBones.LeftHand);
        RightForearm = Bone(human, HumanBodyBones.RightLowerArm);
        LeftForearm = Bone(human, HumanBodyBones.LeftLowerArm);
        RightUpperArm = Bone(human, HumanBodyBones.RightUpperArm);
        LeftUpperArm = Bone(human, HumanBodyBones.LeftUpperArm);
        Head = Bone(human, HumanBodyBones.Head);
        Version++;
        Changed?.Invoke();
        return true;
    }

    private Transform Bone(bool human, HumanBodyBones bone) => human ? animator.GetBoneTransform(bone) : null;

    // 따라갈 수 있는 손인가(꺼진 쿠키 뼈대·지워진 모델의 손은 아니다)
    public bool Usable => RightHand != null && RightForearm != null && RightHand.gameObject.activeInHierarchy;

    // 두 팔(어깨·팔뚝·손)이 모두 있는가 — 두 손 들기 IK
    public bool BothArms => RightUpperArm != null && LeftUpperArm != null && RightForearm != null && LeftForearm != null && RightHand != null && LeftHand != null;
}
