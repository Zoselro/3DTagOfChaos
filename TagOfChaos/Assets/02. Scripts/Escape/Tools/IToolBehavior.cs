using UnityEngine;

// 한 번 쓴 도구가 맞힌 결과(ToolHit 알림 한 건 — 예전 ToolHitReceiver.Apply의 인자 묶음).
public readonly struct ToolHit
{
    public readonly ItemSO Item;
    public readonly int[] Targets;
    public readonly Vector3 Point;
    public readonly int Color;
    public readonly double HitAt;
    public readonly bool Knock;

    public ToolHit(ItemSO item, int[] targets, Vector3 point, int color, double hitAt, bool knock)
    {
        Item = item;
        Targets = targets;
        Point = point;
        Color = color;
        HitAt = hitAt;
        Knock = knock;
    }
}

// 도구 한 종류의 동작(AgentPlan.md 4.2). 수치는 ToolSO, 동작은 여기. 종류별 갈래(switch)를 이 인터페이스의 가상 호출로 바꾼다.
// 새 도구 = ToolBehavior를 물려받은 sealed 클래스 하나 + ToolBehaviors.Default에 한 줄.
public interface IToolBehavior
{
    ToolKind Kind { get; }

    // ---- 규칙(모든 화면·방장이 함께 본다) ----
    bool IsThrown { get; }             // 던지는 도구: 물풍선·섬광탄·껌 수류탄(예전 ToolSO.IsThrown)
    bool HitsArea { get; }             // 떨어진 자리 둘레 모두: 섬광탄·물풍선(예전 ToolSO.HitsArea)
    bool HitsOneTarget { get; }        // 방장이 대상 하나만 남긴다: 둘레가 아닌 던지는 도구·뿅망치(예전 ValidTargets의 max 식)
    bool CanHitMonster { get; }        // 괴물을 맞힌다: 스턴건·섬광탄(예전 ToolSO.CanHitMonsterKind)
    bool CanHitDecoy { get; }          // AI를 맞힌다: 스턴건·물풍선·섬광탄·바주카(예전 DecoyHit.CanHit)
    bool UsedByClick { get; }          // 왼쪽 클릭으로 쓴다(예전 ToolSO.UsedByClick)
    bool TrapsInBubble { get; }        // 맞으면 물방울에 갇힌다: 물풍선
    bool HitsThrower { get; }          // 던진 사람 본인도 대상: 수색 폭탄
    bool SearchesPeople { get; }       // 둘레의 진짜 사람만(술래·AI 제외): 수색 폭탄
    bool HandlesOwnDecoyHits { get; }  // 투사체가 끝날 때 AI 처리를 스스로 한다: 바주카(BazookaExplode)
    bool SavesFromFall { get; }        // 들고 있으면 추락 경고를 하지 않는다: 패러글라이더

    // ---- 쓰는 사람 화면 ----
    bool UsesAimView { get; }          // 우클릭 1인칭 조준(예전 ToolUser.IsAimTool)
    bool FiresFromAim { get; }         // 조준한 상태에서만 쏜다: 스턴건
    bool AimsOwnDecoy { get; }         // 내 AI를 조준해 붙인다: 녹음기
    bool RefundsToolCooldown { get; }  // 방장이 던지기를 거절하면 ToolUser 쿨타임을 돌려준다(수색 폭탄은 NoiseBombPresenter가 따로)
    SoundId UseSound { get; }          // 쓰는 순간의 소리(예전 ToolUser.UseSound)

    void PressUseKey(IToolKeyContext inventory);         // 아이템 사용 키(예전 PlayerInventory의 HeliHat·Paraglider 갈래)
    void BeginUse(IToolUseContext user, int slot, ItemSO item); // 왼쪽 클릭으로 쓰기(예전 ToolUser.Use의 switch)

    // ---- 방장 ----
    // 쓰기 요청을 받아 맞은 대상을 정한다(예전 ToolUseHandler.Apply의 switch). false면 요청을 거절한다.
    bool TryUse(IEscapeHost host, in EscapeRequest request, ToolSO tool, out int[] targets);
    // 투사체가 끝난 자리에서 맞은 대상을 정한다(예전 ProjectileSystem.Conclude의 종류 갈래).
    int[] JudgeLanding(IProjectileLanding landing);

    // ---- 모든 화면 ----
    void PlayUsePose(PlayerActionPose pose);             // 다른 사람이 쓴 동작(던지기·휘두르기·반동)
    void PlayShot(Vector3 from, Vector3 point);          // 쏜 손에서 맞은 곳까지(스턴건 빛줄기)
    void PlayHit(in ToolHit hit);                        // 효과·소리·맞은 사람 반응(예전 ToolHitReceiver.Apply의 switch 2개와 if 줄들)
    void DressFlyingModel(Transform root, Transform model, bool itemModel, float modelScale); // 날아가는 모델 꾸미기
    bool FacesVelocity { get; }                          // 날아가는 모델이 나는 방향을 본다: 바주카 로켓
    void PlayRemoteThrow(Transform thrower, Vector3 origin); // 다른 사람이 던진 순간의 추가 연출(바주카 발사 동작)
}

// 도구별 동작(IToolBehavior.BeginUse)이 쓰는 사람 화면에서 고를 수 있는 쓰기 동작. ToolUser가 명시적으로 구현하므로
// ToolUser 참조로는 부를 수 없고, 이 좁은 창구를 받은 전략만 부른다(예전 ToolUser의 internal 메서드들).
public interface IToolUseContext
{
    void SwingHammer(int slot, ToolSO tool);     // 뿅망치: 내려찍으며 머리가 지난 길을 훑는다
    void ThrowHeld(int slot, ItemSO item);       // 물풍선·섬광탄·껌 수류탄
    void FireStunGun(int slot, ToolSO tool);     // 조준한 방향 첫 대상
    void UseRecorder(int slot);                  // 조준한 내 AI에 녹음기
    void UseOnSelf(int slot);                    // 나에게(스케이트)
    void SummonCarriage(int slot);               // 호박 마차 소환
    void SummonCannon(int slot);                 // 콜라 대포 설치
    void UseAtPoint(int slot, ToolSO tool);      // 기본: 앞쪽 사거리 안 땅에 떨어진 자리 둘레
}

// 도구별 동작(IToolBehavior.PressUseKey)이 아이템 사용 키에서 고를 수 있는 동작. PlayerInventory가 명시적으로 구현한다.
public interface IToolKeyContext
{
    void UseHeldTool();     // 클릭 도구(기본)
    void RequestHatFly();   // 헬리콥터 모자
    void OpenGlider();      // 패러글라이더
}
