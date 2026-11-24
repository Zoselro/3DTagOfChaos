# 발마다 발소리 계획 — 술래·쿠키(2026-11-23)

> 근거: 아래 소스를 직접 읽고, Unity에서 프리팹·Animator 컨트롤러·동작 클립을 읽어 발이 땅에 닿는 시점을 샘플로 쟀다. 경로는 따로 적지 않으면 `Assets/02. Scripts/` 기준이다.
> - `Audio/MonsterAudio.cs`, `Audio/CookieAudio.cs`, `Audio/GameAudio.cs`
> - `Unit/PlayerAnimationDriver.cs`, `Unit/HideOrSeekPlayer.cs`, `Monster/MonsterController.cs`
> - `Escape/DecoyView.cs`, `Escape/DecoyPresenter.cs`, `Escape/Giant/GiantPresenter.cs`
>
> 상태: ⬜ 대기 · ✅ 완료 · ⏸ 결정 대기. **✅ P0~P6 완료(2026-11-23).** 실제로 만든 코드 이름·값은 8장(4장 스니펫은 계획 당시 모양 — `FootContacts` → `FootGait`/`FootGaits`로 바뀜).
> **결정(2026-11-23)**: Q1 A(동작 진행도) · Q2 달리기만 · Q3 동작대로 · **Q4 거대 괴물도 통일**(사용자: "거대 괴물도 통일해서") — 발소리 코드는 `FootstepClock` 하나로.
> **P0에서 바뀐 설계**: 표를 "닿는 지점 목록"이 아니라 **`FootGait`(한 바퀴 걸음 수 `StepsPerLoop` + 발마다 박자 `Phases`)**로 둔다. 거대 괴물 걷기 클립은 한 바퀴에 발마다 12걸음인데, 뒤 왼발이 클립 이음매에서 덜 들려 12번째 걸음이 측정에 잡히지 않는다 — 박자로 두면 빠진 걸음도 채운다. 측정 판정은 높이 10·90% 분위수 사이 70% 위로 들렸다가 30% 아래로 내려옴(§2 값은 첫 측정, 최종 값은 8장).

---

## 0. 요약

- 지금 술래와 쿠키는 **정해진 시간마다** 발소리를 한 번 낸다. 동작과는 상관이 없다.
  - 술래: 0.5초마다
  - 쿠키·AI 미끼: 달릴 때 0.3초마다
- 동작을 재 보니 실제 걸음 간격과 다르다.
  - **술래:** 걷기 동작(1.6초)에서 두 발이 **0.8초마다** 닿는다. 소리는 0.5초마다 나서 발과 계속 어긋난다. 걸음보다 소리가 1.6배 잦다.
  - **쿠키:** 달리기 동작(0.533초)에서 두 발이 **0.267초마다** 닿는다. 소리는 0.3초마다 나서 조금씩 밀린다. 네 걸음쯤 지나면 반 박자가 어긋난다.
- **거대 괴물처럼 발 뼈 높이를 재는 방식은 쿠키에 쓸 수 없다.** 쿠키의 Animator는 `CullUpdateTransforms` 설정이다. 화면 밖(예: 내 등 뒤)에 있으면 뼈를 움직이지 않으므로, 뒤에서 달려오는 쿠키 소리가 사라진다. AI 미끼(`DecoyView.cs:81`)도 같은 설정이다.
- **권장 방식: 동작 진행도로 판정한다.**
  - Animator 상태의 진행도(`normalizedTime`, 0~1)가 "발이 닿는 지점"을 지날 때 소리를 낸다. 지점은 미리 잰 표다.
  - 화면 밖이어도 Animator의 상태 기계는 돌기 때문에 소리가 끊기지 않는다. 뼈를 읽지 않아 비용도 작다.
  - 스킨(캐릭터)이 바뀌어도 같은 컨트롤러와 같은 클립을 쓰므로 표는 하나면 된다.
  - 동작 클립이 나중에 바뀌면 시험이 클립을 다시 재서 표와 다르다고 알려 준다(4.6).

---

## 1. 지금 코드

### 1.1 술래 — `Audio/MonsterAudio.cs`

```csharp
private const float WalkStepInterval = 0.5f;
...
case MonsterMoveState.Walk: nextStep = Time.time; break;   // 걷기 시작하면 바로 한 번
...
private void Update()
{
    if (monster.CurrentMoveState != MonsterMoveState.Walk || Time.time < nextStep) return;
    nextStep = Time.time + WalkStepInterval;
    GameAudio.PlayCharacter(SoundId.MonsterStep, monster);
}
```

- `MonsterController.Awake`(`:145`)가 `AddComponent<MonsterAudio>().Init(this)`로 붙인다.
- Animator는 `MonsterController`의 `[SerializeField] private Animator animator`(`:25`)다. 프리팹 루트에 있고 `cullingMode = AlwaysAnimate`다.
- 밖에서 Animator를 읽을 공개 속성이 없다(진행도는 `GrabKillProgress`만 공개).

### 1.2 쿠키 — `Audio/CookieAudio.cs`

```csharp
private const float RunStepInterval = 0.3f;
...
case PlayerMoveState.Run: nextStep = Time.time; break;
...
if (driver.CurrentState == PlayerMoveState.Run && Time.time >= nextStep && Audible)
{
    nextStep = Time.time + RunStepInterval;
    Play(SoundId.CookieStep);
}
```

- `HideOrSeekPlayer.Awake`(`:371~373`)의 순서: `animator = GetComponent<Animator>()` → `new PlayerAnimationDriver(animator, …)` → `AddComponent<CookieAudio>().Init(this, animationDriver)`.
- `PlayerAnimationDriver`는 `private readonly Animator animator`를 갖고 있지만 공개하지 않는다.
- 걷기·게걸음·뒤로 걷기는 소리가 없다. 숨바꼭질 규칙 D3("쿠키는 작게")에 따라 일부러 그렇게 했다.

### 1.3 AI 미끼 — `Escape/DecoyView.cs`

```csharp
private const float StepInterval = 0.3f;   // CookieAudio.RunStepInterval과 같다
private const float StepAudibleDistance = 25f;
...
if (run && Time.time >= nextStep)
{
    nextStep = Time.time + StepInterval;
    if (NearListener(transform.position)) GameAudio.PlayAt(SoundId.CookieStep, transform.position);
}
```

- 쿠키 프리팹을 겉모습만 남겨 복제한다(`DecoyPresenter.Template`). 그래서 Animator 컨트롤러가 같다(`PlayerAnimator`).
- `Init`에서 `animator.cullingMode = CullUpdateTransforms`로 정하고 `driver = new PlayerAnimationDriver(animator)`를 만든다(`:78~83`).

### 1.4 거대 괴물(참고, 이미 바꿈) — `Escape/Giant/GiantPresenter.cs` `StepFeet`

LateUpdate에서 발 뼈 4개의 높이를 재고, 들렸다가 내려오면 소리를 낸다. 거대 괴물은 Animator가 아니라 PlayableGraph로 돌리고, 그래프는 화면 밖에서도 계산되므로 이 방식이 맞는다. **이번 계획에서는 손대지 않는다**(Q4).

---

## 2. 잰 값 — 발이 닿는 지점(클립 진행도 0~1)

에디터에서 프리팹을 복제해 `AnimationMode.SampleAnimationClip`으로 240칸을 샘플했다. 그리고 발 뼈의 높이(캐릭터 루트 기준)를 쟀다.
- 판정: 발이 높이 범위의 60% 위로 들렸다가 20% 아래로 내려오는 순간을 "닿음"으로 본다. 거대 괴물과 같은 규칙이다.

| 캐릭터 | Animator 상태 → 클립 | 길이 | 발 뼈 | 닿는 지점 | 걸음 간격 | 지금 소리 간격 |
|---|---|---|---|---|---|---|
| 쿠키 | `Run` → `Cookie_Run`(Humanoid) | 0.533초 | `mixamorig:LeftFoot` | **0.192** | 0.267초 | 0.3초 |
| | | | `mixamorig:RightFoot` | **0.708** | | |
| 술래 | `Walk` → `Monster_Walk`(Generic) | 1.600초 | `Foot_R` | **0.475** | 0.8초 | 0.5초 |
| | | | `Foot_L` | **0.975** | | |
| (참고) 쿠키 | `Walk` → `Cookie_Walking` | 1.200초 | 왼발 0.221 · 오른발 0.542 | — | 고르지 않음 | 소리 없음 |

- 쿠키 달리기는 두 발 간격이 0.516으로 거의 반 바퀴라 고르다.
- 술래 걷기는 두 발 간격이 정확히 0.5다.
- 상태 속도: 쿠키 `Run`과 술래 `Walk` 모두 `speed=1`이고 속도 파라미터가 없다. `animator.speed`를 바꾸는 곳은 점프 정점 멈춤(`PlayerAnimationDriver.cs:117`, Jump 상태만)과 물방울에 갇힘(`StunReceiver.cs:45`, 술래 0.35배)뿐이다. 둘 다 진행도가 그대로 따라가므로 따로 처리할 것이 없다.

---

## 3. 방식 비교

| | A. 동작 진행도(권장) | B. 발 뼈 높이(거대 괴물 방식) | C. 동작에 Animation Event 넣기 |
|---|---|---|---|
| 화면 밖 쿠키 | **소리 남**(상태 기계는 돎) | 소리 끊김(`CullUpdateTransforms`) — 막으려면 `AlwaysAnimate`로 바꿔야 해서 AI 50마리 비용이 늘어남 | 소리 남 |
| 비용 | 프레임마다 상태 정보 한 번 | 프레임마다 뼈 2개 변환 | 거의 없음 |
| 정확도 | 클립 기준으로 정확. 섞이는 0.1초 동안은 다음 상태 기준 | 화면에 보이는 대로 | 정확 |
| 바뀌는 에셋 | 없음(코드 표 + 검사 시험) | 없음 | FBX 임포트 설정(클립 4개) |
| 위험 | 클립을 바꾸면 표를 갱신해야 함 → 시험이 잡음 | 컬링, 경사로에서 발 높이 판정이 흔들림 | 같은 클립을 쓰는 다른 곳(컷신 `CinePuppet`, AI 미끼, 결과 화면)에서 "받는 곳 없음" 오류가 남 |

→ **A를 권장한다.**

---

## 4. 코드 변경(A안)

### 4.1 새 파일 `Audio/FootstepClock.cs` — 진행도가 닿는 지점을 지나는지 센다

```csharp
using UnityEngine;

// 걷기·달리기 동작에서 발이 땅에 닿는 순간을 Animator 상태 진행도로 알아낸다(FootstepPlan.md).
// 뼈를 읽지 않는다 — 화면 밖 쿠키(CullUpdateTransforms)도 상태 기계는 돌아서 발소리가 끊기지 않는다.
public sealed class FootstepClock
{
    private readonly Animator animator;
    private readonly int stateHash;
    private readonly float[] contacts; // 발이 닿는 진행도(0~1), FootContacts
    private float last = -1f;          // 지난 프레임 진행도(-1 = 그 상태가 아님)

    public FootstepClock(Animator animator, string stateName, float[] contacts)
    {
        this.animator = animator;
        stateHash = Animator.StringToHash(stateName);
        this.contacts = contacts;
    }

    // 이번 프레임에 땅에 닿은 발 수(보통 0 또는 1). 그 상태가 아니면 0이고 다음에 들어올 때 처음부터 센다.
    public int Tick()
    {
        if (animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null) { last = -1f; return 0; }
        AnimatorStateInfo s = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0);
        if (s.shortNameHash != stateHash) { last = -1f; return 0; }
        float now = s.normalizedTime;
        if (last < 0f || now < last) last = Mathf.Floor(now); // 새로 들어옴(또는 다시 처음부터) — 이번 바퀴 처음부터 센다
        int steps = Crossed(last, now, contacts);
        last = now;
        return steps;
    }

    // (from, to] 사이에서 k + c(정수 k, c = 닿는 지점)를 지난 횟수. 여러 바퀴를 건너뛰어도(프레임이 길 때) 맞게 센다.
    public static int Crossed(float from, float to, float[] contacts)
    {
        if (contacts == null || to <= from) return 0;
        int n = 0;
        foreach (float c in contacts) n += Mathf.FloorToInt(to - c) - Mathf.FloorToInt(from - c);
        return n;
    }
}
```

### 4.2 새 파일 `Audio/FootContacts.cs` — 잰 값 표

```csharp
// 발이 땅에 닿는 동작 진행도(0~1). 값은 클립을 샘플해서 잰 것이다(FootstepPlan.md §2).
// 클립을 바꾸면 FootContactTests가 실패한다 → 메뉴 Tools/TagOfChaos/Audio/Measure Foot Contacts로 다시 재서 고친다.
public static class FootContacts
{
    public const string CookieRunState = "Run";      // PlayerAnimator → Cookie_Run(0.533초)
    public static readonly float[] CookieRun = { 0.192f, 0.708f };   // 왼발, 오른발

    public const string MonsterWalkState = "Walk";   // MonsterAnimator → Monster_Walk(1.6초)
    public static readonly float[] MonsterWalk = { 0.475f, 0.975f }; // 오른발, 왼발
}
```

### 4.3 Animator를 내보내기

`Unit/PlayerAnimationDriver.cs` (쿠키·AI 미끼가 같이 쓴다)

```csharp
public PlayerMoveState CurrentState => currentState;
public Animator Animator => animator;   // 추가: 발소리(FootstepClock)가 상태 진행도를 읽는다
```

`Monster/MonsterController.cs`

```csharp
public MonsterMoveState CurrentMoveState => currentState;
public Animator Animator => animator;   // 추가: 발소리(MonsterAudio → FootstepClock)
```

### 4.4 `Audio/MonsterAudio.cs`

```csharp
public class MonsterAudio : MonoBehaviour
{
    private MonsterController monster;
    private FootstepClock steps;

    public void Init(MonsterController owner)
    {
        monster = owner;
        monster.StateChanged += OnStateChanged;
        steps = new FootstepClock(owner.Animator, FootContacts.MonsterWalkState, FootContacts.MonsterWalk);
    }

    private void OnStateChanged(MonsterMoveState from, MonsterMoveState to)
    {
        switch (to)
        {
            case MonsterMoveState.TentacleDash: GameAudio.PlayCharacter(SoundId.MonsterDash, monster); break;
            case MonsterMoveState.GrabKill: GameAudio.PlayCharacter(SoundId.MonsterGrab, monster); break;
            // Walk: 바로 한 번 내던 것 삭제 — 첫 발은 동작에서 발이 닿을 때(0.475 × 1.6 = 0.76초 뒤)
        }
    }

    private void Update()
    {
        int n = steps.Tick();
        if (n > 0 && monster.CurrentMoveState == MonsterMoveState.Walk) GameAudio.PlayCharacter(SoundId.MonsterStep, monster);
    }
}
```

- **주의(`Init` 순서):** `MonsterController.Awake`(`:145`)에서 `MonsterAudio.Init`을 부를 때 `animator`가 이미 채워져 있는지 확인한다. `[SerializeField]`라 프리팹 값이 있어서 Awake 전에 채워진다. 그래도 `FootstepClock`이 `animator == null`을 견디게 만들어 두었다.
- 걷기를 시작한 순간에 바로 나던 첫 소리가 사라진다. 첫 발이 0.76초 뒤에 나므로 "출발할 때 바로 쿵"이 필요하면 Q3에서 정한다.

### 4.5 `Audio/CookieAudio.cs`

```csharp
private FootstepClock runSteps;

public void Init(HideOrSeekPlayer owner, PlayerAnimationDriver animationDriver)
{
    cookie = owner;
    driver = animationDriver;
    life = GetComponent<CookieLifeStatePresenter>();
    driver.StateChanged += OnStateChanged;
    runSteps = new FootstepClock(driver.Animator, FootContacts.CookieRunState, FootContacts.CookieRun);
}
// OnStateChanged: "case PlayerMoveState.Run: nextStep = Time.time; break;" 삭제

private void Update()
{
    if (grabCheckAt > 0f && Time.time >= grabCheckAt) { ... 그대로 ... }
    int n = runSteps.Tick();   // 매 프레임 불러야 진행도를 놓치지 않는다
    if (n > 0 && driver.CurrentState == PlayerMoveState.Run && Audible) Play(SoundId.CookieStep);
}
```

- `RunStepInterval`과 `nextStep`을 지운다.
- 내 쿠키는 2D, 남의 쿠키는 3D다(`GameAudio.PlayCharacter` 그대로).

### 4.6 `Escape/DecoyView.cs`

```csharp
// 필드: StepInterval·nextStep 삭제
private FootstepClock runSteps;

// Init 안, driver를 만든 뒤
driver = new PlayerAnimationDriver(animator);
runSteps = new FootstepClock(animator, FootContacts.CookieRunState, FootContacts.CookieRun);

// Tick 안(지금 :177~181 자리)
SetMotion(run ? PlayerMoveState.Run : PlayerMoveState.Walk, 0);
if (runSteps != null && runSteps.Tick() > 0 && run && NearListener(transform.position))
    GameAudio.PlayAt(SoundId.CookieStep, transform.position);
```

- 달리지 않는 프레임에도 `Tick`이 불려야 다음에 달리기를 시작할 때 처음부터 센다. 그래서 `Tick`을 `pose.Moving` 밖, Tick 앞부분에서 한 번 부르고 결과만 아래에서 쓰도록 둔다. 실제 수정 때 정확한 자리를 다시 확인한다.
- `NearListener`(25 m 안에서만 소리)는 그대로 둔다. AI 50마리의 발소리가 맵 전체에 쌓이지 않게 하는 장치다.

### 4.7 에디터 도구와 시험

`Assets/Editor/Audio/FootContactMeasure.cs`(새 파일, 메뉴 `Tools/TagOfChaos/Audio/Measure Foot Contacts`)
- 이번에 쓴 샘플 코드를 정리한 것이다. 프리팹을 숨긴 부모 밑에 복제하고, `AnimationMode.SampleAnimationClip`으로 240칸을 잰 뒤 지점을 Console에 찍는다.

```csharp
public static float[] Measure(GameObject prefab, AnimationClip clip, string[] footBones, int samples = 240)
{
    // 숨긴 부모 밑에 복제(Awake가 돌지 않게) → AnimationMode로 샘플 → 발 높이(루트 기준)
    // → 범위 60% 위로 들렸다가 20% 아래로 내려오는 지점(진행도)을 발마다 하나
}
```

`Assets/Editor/Tests/FootstepTests.cs`(새 파일)
- `Crossed_CountsEachContactOnce`: (0, 0.5]는 왼발 1, (0.5, 1.0]은 오른발 1, (0.9, 2.3]은 3을 센다. 건너뛴 바퀴, 처음 들어올 때 `Floor`도 확인한다.
- `FootContacts_MatchClips`: `Cookie_Run`과 `Monster_Walk`를 다시 재서 표와 ±0.03 안인지 본다. 클립이 바뀌면 실패한다.
- `Controllers_HaveStates`: `PlayerAnimator`에 `Run`이, `MonsterAnimator`에 `Walk`가 있고 그 상태의 클립이 위 클립인지 본다.
- 소스 검사: `MonsterAudio`·`CookieAudio`·`DecoyView`에 `WalkStepInterval`·`RunStepInterval`·`StepInterval`이 남아 있지 않고 `FootstepClock`을 쓰는지 본다.

### 4.8 카탈로그 — 바꿀 것 없음

`SoundCatalog.asset`에서 읽은 값:
- `CookieStep`: 쿨다운 0, 동시 재생 8개
- `MonsterStep`: 쿨다운 0, 동시 재생 4개

0.267초와 0.8초 간격에서 걸음이 빠지지 않는다.

---

## 5. 단계

| 단계 | 내용 | 확인 | 상태 |
|---|---|---|---|
| P0 | 결정(6장) 받기 (카탈로그 쿨다운은 확인함 — 4.8) | — | ✅ |
| P1 | `FootstepClock`·`FootGait`(`FootGaits`) + 에디터 측정 메뉴 `FootContactMeasure` | 컴파일 오류 0 | ✅ |
| P2 | `PlayerAnimationDriver.Animator`·`MonsterController.Animator` + `MonsterAudio`·`CookieAudio`·`DecoyView` 교체 | 컴파일 오류 0 | ✅ |
| P3 | `FootstepTests` + 기존 `AudioTests`·`SfxReplace1123Tests`·`DecoyAiTests` | 통과 | ✅ 74/74(관련), 전체에서 실패 2개는 이전부터 있던 에셋 값(Request1107 SpawnChance·Request1122 음악 길이) |
| P4 | Play Mode(오프라인): 술래 걷기·쿠키 달리기·AI 미끼 달리기마다 소리 시각 기록. 간격이 0.8초·0.267초인지, 카메라를 돌려 쿠키가 화면 밖일 때도 소리가 나는지 확인 | Console 0 | ✅ (8.3) |
| P5 | 사용자 듣기 확인 | 사용자 | ✅ 사용자가 직접 재현("sfx 잘 들어갔네") |
| P6 | 문서: 이 계획 결과, `SoundReplacementList.md` `MonsterStep`·`CookieStep` 줄("0.5초마다" → "발이 닿을 때마다") | — | ✅ |

P4에서 확인할 수 있는 것은 소리가 나는 시각과 간격까지다. 화면 속 발과 맞게 들리는지는 직접 들어 봐 주셔야 한다(P5).

---

## 6. 결정이 필요한 질문

| # | 질문 | 선택지 | 권장 |
|---|---|---|---|
| **Q1** | 판정 방식 | A 동작 진행도 / B 발 뼈 높이(쿠키 Animator를 `AlwaysAnimate`로 바꿔야 함) / C Animation Event | **A** |
| **Q2** | 쿠키가 걷기·게걸음·뒤로 걷기를 할 때도 발소리를 낼까? 지금은 규칙 D3("쿠키는 작게")에 따라 달리기만 소리가 난다. | 달리기만(지금 규칙) / 걷기도 작게 | **달리기만** |
| **Q3** | 술래 발소리가 0.5초에서 0.8초 간격으로 **드물어진다**. 걷기를 시작한 순간에 바로 나던 첫 소리도 사라진다(첫 발은 0.76초 뒤). | 동작대로(드물어짐) / 동작대로 + 걷기 시작할 때 한 번 더 | **동작대로** — 화면과 맞추는 것이 이번 목표 |
| **Q4** | 거대 괴물도 같은 진행도 방식으로 통일할까? | 그대로(뼈 높이, 이미 확인함) / 통일 | ~~그대로~~ → **통일(사용자 결정)** — 진행도 = `walkTime / WalkClip.length` |

---

## 7. 위험

| 위험 | 대응 |
|---|---|
| 동작 클립을 바꾸거나 새 클립으로 갈아 끼우면 표가 틀어진다 | `FootContacts_MatchClips` 시험이 실패한다 → 측정 메뉴로 다시 잰다 |
| 상태가 섞이는 동안(전환 0.1초) 진행도가 다음 상태 기준이라 첫 발이 살짝 이를 수 있다 | 다음 상태 진행도를 쓰므로 그 상태의 첫 발 시점은 맞다. 들어 보고 어색하면 전환이 끝난 뒤부터 세도록 바꾼다 |
| 남의 쿠키 상태는 네트워크로 늦게 바뀌어(약 0.1~0.2초) 화면마다 박자가 다르다 | 각 화면은 자기 화면의 동작에 맞춘다. 화면 속 발과는 맞는다 |
| 스케이트·글라이더처럼 `Run` 상태로 움직이는데 발을 딛지 않는 경우 | 지금도 똑같이 발소리가 난다. P4에서 스케이트 중 상태를 확인하고, `Run`이면 따로 막을지 묻는다 |

---

## 8. 결과 (2026-11-23)

### 8.1 만든 것·바꾼 것

| 파일 | 내용 |
|---|---|
| `Audio/FootGait.cs` **새** | `FootGait`(Animator 상태 이름, 한 바퀴 걸음 수 `StepsPerLoop`, 발 뼈 이름 `Feet`, 발마다 박자 `Phases`) + 표 `FootGaits.CookieRun`·`MonsterWalk`·`GiantWalk` |
| `Audio/FootstepClock.cs` **새** | `Tick(animator, onStep)`(상태·넘어가는 중인 다음 상태의 진행도), `Advance(progress, onStep)`, `Crossings`. 상태에 새로 들어오면 그 순간부터 센다(한꺼번에 울리지 않게). 긴 프레임에 같은 발이 여러 번 지나도 한 번만 낸다 |
| `Unit/PlayerAnimationDriver.cs` | `public Animator Animator` |
| `Monster/MonsterController.cs` | `public Animator Animator` |
| `Audio/MonsterAudio.cs` | `WalkStepInterval`(0.5초) 삭제 → `FootstepClock(FootGaits.MonsterWalk)` |
| `Audio/CookieAudio.cs` | `RunStepInterval`(0.3초) 삭제 → `FootstepClock(FootGaits.CookieRun)` |
| `Escape/DecoyView.cs` | `StepInterval` 삭제 → Tick 맨 앞에서 매 프레임 `runSteps.Tick` → 달리기·25 m 안일 때 소리 |
| `Escape/Giant/GiantPresenter.cs` | 발 높이 판정(`StepFeet`, `FootUpHeight`·`FootDownHeight`, `footUp`) 삭제 → LateUpdate에서 `steps.Advance(walkTime / WalkClip.length, stepping ? FootDown : null)`. 앞발(0·1번)만 흔들림 |
| `Editor/Audio/FootContactMeasure.cs` **새** | 메뉴 `Tools/TagOfChaos/Audio/Measure Foot Contacts` — 모델·클립을 샘플해 박자를 Console에 찍는다 |
| `Editor/Tests/FootstepTests.cs` **새** | 셈 2개, 클립 대조(`Gaits_MatchAnimationClips`), 컨트롤러 클립 확인, 소스 검사 — 5개 |

### 8.2 표(최종 값)

| 표 | 상태 → 클립 | 걸음 수 | 발 → 박자 |
|---|---|---|---|
| `CookieRun` | `Run` → `Cookie_Run` 0.533초 | 1 | 왼발 0.146 · 오른발 0.658 |
| `MonsterWalk` | `Walk` → `Monster_Walk` 1.6초 | 1 | 왼발 0.963 · 오른발 0.463 |
| `GiantWalk` | (PlayableGraph) `MixedMonster/Monster_Walk` 5.967초 | 12 | FL 0.761 · FR 0.269 · BL 0.007 · BR 0.521 |

- 측정 도구로 다시 잰 값이 표와 같다. 거대 괴물 걸음은 표 박자에서 최대 0.036걸음(약 0.018초) 벗어난다.
- 뒤 왼발은 이음매에서 11번만 잡히지만, 박자로 12번째 걸음을 채운다.

### 8.3 Play Mode 확인(오프라인 방, 소리 시작 시각 기록)

| 확인 | 결과 |
|---|---|
| 쿠키 달리기(본인, `PlayerInput.EditorMove`·`EditorRunHeld`) | `CookieStep` 2D, 간격 **0.27초**(1.37 → 1.64 → 1.90 → 2.17). 달리기가 끝나면 멈춤(걷기는 소리 없음 — D3) |
| 술래 걷기(본인) | `MonsterStep` 2D, 간격 **0.80초**(0.14 → 0.95 → 1.75 → 2.55 …) |
| AI 미끼 달리기(술래 화면, 25 m 안) | `CookieStep` 3D, 간격 **0.27초** |
| **AI 미끼가 화면 밖**(렌더러를 꺼서 Animator가 뼈를 멈춤 — `CullUpdateTransforms`) | 발소리가 그대로 **0.27초**마다 남 → 뼈를 읽지 않는 진행도 방식이 목적대로 동작 |
| 거대 괴물 걷기 | `GiantStep` 3D, 간격 속도 3에서 **0.26초**, 속도 4에서 **0.20초**, 네 발 고르게 |
| 술래가 AI 미끼를 잡음(사용자 요청으로 함께 재현) | `MonsterGrab` 2D(잡기 시작) → 1.54초 뒤 `MonsterSquash` 3D(AI 자리) → 0.14초 뒤 `CookieCrumble` 3D. 사용자가 직접 잡아 보고 확인 |
| Console | 오류 0. 경고 3개: 진단 도구 `[NetJump] AI n jumped 2.5~3.0 m in one frame`(AI 3·6·10). 시험에서 방장 상태에 AI를 직접 넣고, 술래를 AI 옆으로 매 프레임 순간이동시킨 동안 났다. 발소리 코드는 위치를 바꾸지 않으므로 이번 변경과는 무관하다고 보지만, 시험 없이 다시 확인하지는 않았다 |

- 기록 중 확인 명령이 에디터를 잠깐 멈추면, 그 프레임에 여러 박자가 지나 소리가 가깝게 붙는다. 이것은 시험 도구 때문이고, 게임에서는 프레임이 고르면 생기지 않는다.
- 오프라인 방에서 술래로 들어가면 AI 미끼가 없다. AI는 술래가 아닌 플레이어 1명당 10마리이고, 거대 괴물이 나오면 모두 사라진다. 그래서 시험에서는 방장 상태에 AI 10마리를 직접 넣었다(`EscapeAuthority.State.Decoys` + `Commit`). 이 코드는 시험용이고 게임 코드에는 넣지 않았다.

