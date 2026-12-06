using UnityEngine;
using TagOfChaos.Networking;

// 기절(EscapePlan.md §1.8, D24·D29). 쿠키·스파이·괴물 모두 도구에 맞으면 잠깐 움직일 수 없고, 머리 위에 별이 빙글빙글 돈다.
// 움직임 잠금은 본인 클라이언트의 캐릭터 코드가 IsStunned를 보고 한다(HideOrSeekPlayer.IsMovementLocked,
// MonsterController). 별 이펙트는 모든 클라이언트에 보인다. 캐릭터가 Awake에서 붙인다.
public class StunReceiver : MonoBehaviour
{
    private const int StarCount = 3;

    private float stunnedUntil;
    private Transform starRoot;
    private float headHeight = 2.2f;

    public bool IsStunned => Time.time < stunnedUntil;

    // Request1206 Q11 순간이동 출발 중 맞은 기절: 연출이 끝난 뒤(Time.time 기준 atTime)에 apply를 부른다(같은 연출 중 여러 번 맞으면 모두).
    private float deferredAt;
    private System.Action deferred;

    public void Defer(float atTime, System.Action apply)
    {
        if (apply == null) return;
        deferredAt = deferred == null ? atTime : Mathf.Max(deferredAt, atTime);
        deferred += apply;
    }

    public bool HasDeferred => deferred != null;   // 시험용

    // 물풍선에 갇힘(Request1009Plan.md §45.7 — 옛 감옥 풍선을 합쳤다): 맞는 순간(hitAt, PhotonNetwork.Time)부터 5 m 공중의 물방울 안에
    // seconds 동안 갇힌다 — 움직일 수 없고, 괴물은 갇힌 쿠키를 잡지 못한다(MonsterGrabKillTrigger). 그 뒤 물방울이 터지고 떨어진다.
    // 별 대신 물방울이 보인다. 모든 화면이 같은 시각표로 돈다(늦게 받은 화면은 지난 만큼 건너뛴다).
    public const float FallStunSeconds = 0.8f; // 터진 뒤 떨어져 착지할 때까지 움직이지 못함
    private float jailedUntil;
    private WaterBubbleView bubble;
    private Animator trappedAnimator;
    private float animatorSpeed = 1f;
    public bool IsJailed => Time.time < jailedUntil;
    // 갇힌 시각표(Time.time) — 몸을 직접 옮길 수 없는 AI(DecoyView)가 떠오름·떨어짐을 이 값으로 그린다(§76 A7).
    public float JailStartedAt { get; private set; } = -10f;
    public float JailReleaseAt => jailedUntil;

    public void Trap(double hitAt, float seconds)
    {
        if (seconds <= 0f) return;
        float start = Time.time - (float)(Net.Clock.Time - hitAt);
        float release = start + seconds;
        if (release <= Time.time) return;
        if (!IsJailed) JailStartedAt = start;
        jailedUntil = Mathf.Max(jailedUntil, release);
        stunnedUntil = Mathf.Max(stunnedUntil, release + FallStunSeconds);
        if (starRoot != null) starRoot.gameObject.SetActive(false);
        if (bubble == null) bubble = WaterBubbleView.Create(transform);
        var pose = GetComponent<PlayerActionPose>();
        if (pose != null) pose.SetTrapped(true);
        else
        {
            Animator a = GetComponentInChildren<Animator>();
            if (a != null && trappedAnimator == null) { trappedAnimator = a; animatorSpeed = a.speed; a.speed = 0.35f; } // 괴물: 느린 대기 동작
        }
        var view = GetComponent<NetEntity>();
        if (view == null || view.IsMine) WaterTrapMotion.Begin(gameObject, start, release);
        GameAudio.PlayAt(SoundId.BalloonSplash, transform.position);
    }

    private void EndTrap()
    {
        if (bubble != null) bubble.Burst();
        bubble = null;
        var pose = GetComponent<PlayerActionPose>();
        if (pose != null) pose.SetTrapped(false);
        if (trappedAnimator != null) trappedAnimator.speed = animatorSpeed;
        trappedAnimator = null;
    }

    public void Init(float characterHeight)
    {
        headHeight = characterHeight;
    }

    // §99.8 스턴건 감전: 별 대신 몸에 번개 + (쿠키·AI) 쓰러졌다 일어남. 움직임 잠금은 Stun과 같다(본인 캐릭터 코드가 IsStunned를 본다).
    public void Shock(float seconds, bool knockdown)
    {
        if (seconds <= 0f) return;
        stunnedUntil = Mathf.Max(stunnedUntil, Time.time + seconds);
        if (starRoot != null) starRoot.gameObject.SetActive(false);
        ShockFx.On(gameObject, headHeight).Begin(seconds, knockdown);
    }

    // stars = false: 별 없이 잠깐 멈칫만(권투 글러브 한 대, §68 GP3).
    public void Stun(float seconds, bool stars = true)
    {
        if (seconds <= 0f) return;
        if (!stars) { stunnedUntil = Mathf.Max(stunnedUntil, Time.time + seconds); return; }
        if (!IsStunned && TryGetComponent(out IGameCharacter character)) GameAudio.PlayCharacter(SoundId.StunStars, character); // 별이 도는 순간(S4)
        stunnedUntil = Mathf.Max(stunnedUntil, Time.time + seconds);
        EnsureStars();
        starRoot.gameObject.SetActive(!IsJailed); // 물방울 안에서는 별을 띄우지 않는다
    }

    private void Update()
    {
        if (deferred != null && Time.time >= deferredAt)
        {
            System.Action run = deferred;
            deferred = null;
            run();
        }
        if (bubble != null && !IsJailed) EndTrap();
        if (starRoot == null || !starRoot.gameObject.activeSelf) return;
        if (IsJailed) { starRoot.gameObject.SetActive(false); return; }
        if (!IsStunned)
        {
            starRoot.gameObject.SetActive(false);
            return;
        }
        starRoot.position = transform.position + Vector3.up * headHeight;
        starRoot.Rotate(0f, 240f * Time.deltaTime, 0f, Space.World);
    }

    // 별 이펙트는 미리 한 번 만들어 두고 켜고 끈다(최적화). 크기는 캐릭터 키에 맞춘다.
    private void EnsureStars()
    {
        if (starRoot != null) return;
        starRoot = new GameObject("StunStars").transform;
        starRoot.SetParent(transform, true);
        float radius = Mathf.Max(0.35f, headHeight * 0.18f);
        float size = Mathf.Max(0.12f, headHeight * 0.06f);
        for (int i = 0; i < StarCount; i++)
        {
            var star = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(star.GetComponent<Collider>());
            star.name = "Star";
            star.transform.SetParent(starRoot, false);
            star.transform.localPosition = Quaternion.Euler(0f, i * 360f / StarCount, 0f) * Vector3.forward * radius;
            star.transform.localScale = Vector3.one * size;
            EscapeVisuals.Tint(star, new Color(1f, 0.92f, 0.2f), 2f);
        }
        starRoot.gameObject.SetActive(false);
    }
}
