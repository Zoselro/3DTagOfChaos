# 수정 계획: research.md 11차 V-01 ~ V-19 (2026-11-23)

> 근거: `Plan.md/research.md` 11차와 **2026-11-23 작업 트리 원문**(Unity MCP로 받은 사본)을 다시 읽은 결과다. 경로는 따로 적지 않으면 `Assets/02. Scripts/`, 줄 번호는 이 사본 기준이다.
> 진행: 2026-11-23 사용자 승인(Q1 바주카+밟기 보호·기절도 막음, Q2 진단 도구 유지, Q3 맵 피하기 그대로, Q4 시험 도구·마녀 설정 그대로, Q5 P10 나중에). 2대 이상 멀티 확인은 사용자가 하며, 그전까지 해당 항목은 "멀티 확인 대기"로 둔다.
> **진행 결과(2026-11-23)**: P0~P9·P11 ✅ 모두 완료(P6 뒤 한 번 멈췄다가 사용자 요청으로 P7부터 이어 함). 남은 것: 2대 이상 멀티 확인(V-01·V-02·V-05·V-11 — 사용자), V-07 상태 줄이기 별도 계획, P10 구조 정리 별도 계획(Q5), `SkyFallRules.GliderCatchHeight` 규칙 미구현 여부 확인.
> 전체 EditMode(P6 뒤, P8 뒤 두 번): 실패는 이번 수정과 무관한 에셋 값 시험 2개뿐(P6 뒤 534/536). 실패 2개는 이번 수정과 무관한 에셋 값 시험 — `Request1107Tests.Settings_HaveModelClipsAndSlimeCharacter`(거대 괴물 `SpawnChance` 에셋이 1.0, 시험은 0.3 — §76부터 알려진 실패), `Request1122Tests.BakeryPaint_IsTheChosen55sTwinRestCascadeHarp`(음악 길이 56.16초, 시험은 55초).
> 상태: ⬜ 대기 · 🔄 진행 · ✅ 완료 · ⏸ 결정 대기. **이 문서는 계획이다. 승인 전에는 코드를 고치지 않는다**(`Claude.md` 규칙).
> 진행 규칙: 단계마다 C# 컴파일 오류·Console 예외/경고를 확인하고, EditMode 시험과 Play Mode(오프라인)로 확인한다. 코드에는 한글을 쓰지 않는다(주석만 한글). 단계를 마치면 이 문서에 ✅로 표시한다.

---

## 0. 원문을 다시 읽고 바로잡은 것 (research.md 정정)

| ID | 보고서 판정 | 다시 읽은 결과 | 조치 |
|---|---|---|---|
| **V-06** | Medium · FOV를 4곳이 저장·복원 | **결함 아님 → Info로 내림.** `MonsterJarStage.cs:51`은 자기 전용 카메라(`JarCamera`, RenderTexture)라 메인 카메라와 무관하다. `ToolUser.cs:83-85`는 매 프레임 `cam.fieldOfView = baseFov * zoom`을 다시 쓰고, `BazookaSkill.cs:166-174`도 매 프레임 `MoveTowards`로 다시 쓴다. 그래서 `WitchRevealCamera`(실행 순서 1000, 매 프레임 덮어씀)가 연출을 끝내고 `ownFov`로 되돌리면 다음 프레임에 각자 원래 값으로 돌아온다. 고착 경로를 찾지 못했다 | 수정 없음. research.md 표에서 V-06을 Info로 고친다 |
| **V-05** | Medium · 메시지 큐 강제 켜기 6곳 | **원인이 더 구체적이다.** PUN 원문 `PhotonNetworkPart.NewSceneLoaded`(1468-1475)는 `loadingLevelAndPausedNetwork`이면 `_AsyncLevelLoadingOperation = null`로 만들고 큐를 켠다. `PunSceneLoad`가 취소된 옛 로드를 되살리면(§46 후속) **옛 씬이 먼저 열리는 순간 PUN이 스스로 큐를 켜고 새 로드 참조를 버린다.** 그러면 새 씬이 열릴 때까지 메시지가 옛 씬에서 처리되고, `PunSceneLoad.IsBusy`도 새 로드가 진행 중인데 `false`가 된다. `GameManager`·`PlayerSpawner`의 강제 켜기는 이것을 거든다 | 4장 P3에서 원인부터 고친다. 확신 "추가 확인 필요" → "가능성 높음" |
| **V-03** | Medium | 비용 대부분은 `NetJumpProbe`의 매 프레임 문자열이다. `StallWatch`(단계당 델리게이트 1번·250 ms 쉬는 스레드)와 `LoadTiming`(씬 전환 때만 로그)은 가볍다. 게다가 §73에서는 **실제 플레이어 빌드 로그(`[LoadTiming]`·`[Stall]`)로 원인을 찾았다** — 빌드에서 끄면 현장 진단을 잃는다 | 할당만 없앤다(P4). 빌드에서 끌지는 Q2로 묻는다 |

---

## 1. 단계 개요

| 단계 | 대상 | 내용 | 위험 | 확인 | 상태 |
|---|---|---|---|---|---|
| P0 | — | 사전 확인: 원문이 계획 작성 시점과 같은지, Console 0건 | — | `get_sha`·`read_console` | ✅ 2026-11-23 — 대상 18파일 원문 동일(끝 빈 줄 차이만), Console 0 |
| P1 | **V-01** | 방장 교체 뒤 거대 괴물이 지난 밟기를 다시 판정하지 않게 | 낮음 | EditMode 새 시험 + 2대 | ✅ 2026-11-23 구현·EditMode 1/1·Play Mode 확인 — 멀티 확인 대기 |
| P2 | **V-02** | 결과 화면 자동 복귀를 방장 교체에 맞게 | 낮음 | 2~3대 | ✅ 2026-11-23 구현·Play Mode 확인 — 멀티 확인 대기 |
| P3 | **V-05** | 되살린 로드 동안 큐를 잡아 두기 + 강제 켜기 2곳 삭제 | 중간 | EditMode + 2대 씬 이동 | ✅ 2026-11-23 구현·EditMode 24/24·Play Mode 재현 확인 — 멀티 확인 대기 |
| P4 | **V-03** | `NetJumpProbe` 할당 없애기(경고할 때만 문자열) | 매우 낮음 | Play Mode·프로파일러 | ✅ 2026-11-23 구현·Play Mode 측정 |
| P5 | V-11·V-12·V-15·V-19 | 작은 정합성 고침 4건 | 낮음 | EditMode | ✅ 2026-11-23 구현·EditMode·Play Mode 확인 (V-11 멀티 확인 대기) |
| P6 | V-13·V-14 | 스폰 지점 캐시·녹음기 조준의 매 프레임 검색 제거 | 매우 낮음 | Play Mode | ✅ 2026-11-23 구현·EditMode·Play Mode 확인 |
| P7 | **V-04** | 바주카·거대 괴물 밟기 보호 규칙(처치·기절 모두) | 중간 | Play Mode | ✅ 2026-11-23 구현·EditMode·Play Mode 확인 |
| P8 | V-16 | 죽은 코드 정리 | 매우 낮음 | 컴파일·EditMode | ✅ 2026-11-23 정리·컴파일·EditMode·Play Mode 확인 |
| P9 | V-07 | 상태 크기 측정 → 결과에 따라 결정 | — | Play Mode 측정 | ✅ 2026-11-23 측정 — 4 KB 넘음, 줄이기는 별도 계획 |
| P10 | V-08·V-09·V-10·V-17·V-18 | 구조 정리(동작 변경 없음) — **이번 범위 밖, 나중에 별도 계획·승인** | 중간 | 넓은 회귀 | ⏸ 보류(Q5) |
| P11 | 문서 | research.md 정정(0장)·결과 기록·`Plan.md/README.md` 갱신 | — | — | ✅ 2026-11-23 — research.md 11차 표·상세 정정(V-03·V-05·V-06)·조치 현황, 부록 Z 원문 그대로, README 목록 갱신 |

새 시험은 한 파일에 모은다: `Assets/Editor/Tests/Audit11Tests.cs`.

---

## 2. P1 — V-01 거대 괴물 지난 밟기 재판정

### 2.1 현재 코드 (`Escape/Giant/GiantBrain.cs`)

```csharp
// 38
private double judgedStompAt = -1;

// 63-86
private void Update()
{
    if (!PhotonNetwork.IsMasterClient || manager == null)
    {
        hasState = false; // 방장이 되면 방 속성에서 다시 읽는다
        return;
    }
    if (!hasState)
    {
        if (!GiantState.TryGetCurrent(out state)) return;
        hasState = true;
    }
    ...
    // 발이 닿는 순간 판정(매 프레임 — 생각 주기에 묶이지 않게)
    if (state.StompAt > 0 && state.StompAt != judgedStompAt && now >= state.StompAt + GiantRules.StompImpactSeconds)
    {
        judgedStompAt = state.StompAt;
        Judge(state.StompCenter);
    }
```

`state.StompAt`은 다음 밟기 전까지 지워지지 않는다. 방장이 아니던 클라이언트의 `judgedStompAt`은 −1이다. 그래서 방장이 되는 첫 프레임에 위 조건이 참이 되어, 지난 밟기 자리(`StompCenter`)에서 `Judge`가 다시 돈다.

### 2.2 수정

판단을 순수 함수로 `GiantRules`에 둔다(시험 가능). `Escape/Giant/GiantRules.cs`의 밟기 상수 묶음(32-37) 아래에 추가한다.

```csharp
    // 밟기 판정 창(research.md V-01): 발이 닿은 뒤 이 시간 안에만 판정한다 — 방장이 늦게 알게 된 지난 밟기는 다시 판정하지 않는다.
    public const float StompJudgeWindow = 2f;

    // 지금 이 밟기를 판정해야 하는가.
    public static bool ShouldJudgeStomp(double stompAt, double judgedAt, double now) =>
        stompAt > 0 && stompAt != judgedAt
        && now >= stompAt + StompImpactSeconds
        && now < stompAt + StompImpactSeconds + StompJudgeWindow;

    // 방장이 상태를 이어받을 때: 발이 이미 닿은 밟기는 이전 방장이 판정했다고 본다. 아직 닿지 않았으면 새 방장이 판정한다.
    public static double AdoptJudgedStomp(double stompAt, double judgedAt, double now) =>
        stompAt > 0 && now >= stompAt + StompImpactSeconds ? stompAt : judgedAt;
```

`GiantBrain.Update`를 고친다.

```csharp
        if (!hasState)
        {
            if (!GiantState.TryGetCurrent(out state)) return;
            hasState = true;
            judgedStompAt = GiantRules.AdoptJudgedStomp(state.StompAt, judgedStompAt, PhotonNetwork.Time); // V-01
        }
        ...
        if (GiantRules.ShouldJudgeStomp(state.StompAt, judgedStompAt, now))
        {
            judgedStompAt = state.StompAt;
            Judge(state.StompCenter);
        }
```

- `StompJudgeWindow`(2초)는 두 번째 안전장치다. 저사양 방장의 프레임이 잠깐 멈춰도 정상 밟기를 놓치지 않을 만큼 넉넉하다(다음 밟기는 `StompSeconds + StompCooldown` = 1.2초 뒤부터라, 창이 겹쳐도 `StompAt`이 바뀌어 각각 판정된다).
- 교체 순간 발이 아직 닿지 않은 밟기(0.4초 창)는 새 방장이 판정한다. 다만 이전 방장이 들고 있던 `stompUnit`(내리찍을 텐트·건물, 지역 필드)은 넘어오지 않는다. 그 한 번은 둘레 소품(`PropsAround`)만 맞는다 — 받아들인다(텐트·건물 한 단계가 덜 깎일 뿐).

### 2.3 시험 (`Audit11Tests.cs`)

```csharp
[Test]
public void GiantStomp_NotJudgedAgainAfterMasterSwitch()
{
    double stomp = 100.0;
    double afterImpact = stomp + GiantRules.StompImpactSeconds + 0.1;
    // 새 방장은 발이 이미 닿은 밟기를 판정된 것으로 이어받는다
    double judged = GiantRules.AdoptJudgedStomp(stomp, -1, afterImpact + 30.0);
    Assert.AreEqual(stomp, judged);
    Assert.IsFalse(GiantRules.ShouldJudgeStomp(stomp, judged, afterImpact + 30.0));
    // 발이 닿기 전에 이어받으면 새 방장이 판정한다
    double early = GiantRules.AdoptJudgedStomp(stomp, -1, stomp + 0.1);
    Assert.AreEqual(-1, early);
    Assert.IsTrue(GiantRules.ShouldJudgeStomp(stomp, early, afterImpact));
    // 판정 창이 지난 밟기는 판정하지 않는다
    Assert.IsFalse(GiantRules.ShouldJudgeStomp(stomp, -1, stomp + GiantRules.StompImpactSeconds + GiantRules.StompJudgeWindow + 0.01));
}
```

### 2.4 결과 ✅ (2026-11-23)
- `GiantRules.StompJudgeWindow`·`ShouldJudgeStomp`·`AdoptJudgedStomp` 추가, `GiantBrain.Update`가 이어받을 때 `AdoptJudgedStomp`, 판정은 `ShouldJudgeStomp`.
- 컴파일 오류 0, Console 오류·경고 0. EditMode `Audit11Tests.GiantStomp_NotJudgedAgainAfterMasterSwitch` 통과.
- Play Mode(CandyForest, 오프라인 거대 괴물): 밟기 판정 정상(`[Giant] Stomped actor 1 … 2.6 m`). 밟은 뒤 `hasState=false`·`judgedStompAt=-1`로 새 방장을 흉내 내자 `judgedStompAt`이 지난 밟기 시각(49.924)으로 복원되고 다시 판정하지 않았다.
- 남은 것: 2대 멀티(방장 창 닫기) — 사용자.

### 2.5 확인·영향
- Play Mode(오프라인, `OfflineModeBootstrap` 거대 괴물 켬): 밟기가 평소처럼 사람을 판정하는지 본다(`[Giant] Stomped` 로그).
- 2대: 밟은 뒤 그 자리에 다른 쿠키를 세우고 방장 창을 닫는다. 새 방장 로그에 같은 `StompAt`의 판정이 다시 나오지 않아야 한다.
- 영향: `GiantBrain`·`GiantRules`만. `GiantPresenter`·`DestructionPresenter`는 `StompAt`을 연출에 그대로 쓰므로 건드리지 않는다. `GiantState` 형식은 바꾸지 않는다.

---

## 3. P2 — V-02 결과 화면 자동 복귀

### 3.1 현재 코드 (`Monster/ResultScreenController.cs`)

```csharp
// 177-197
private IEnumerator AutoReturnCountdown()
{
    float remaining = autoReturnDelay;
    while (remaining > 0f)
    {
        if (lobbyButtonCountdownText != null)
            lobbyButtonCountdownText.text = string.Format(lobbyCountdownFormat, Mathf.CeilToInt(remaining));
        remaining -= Time.deltaTime;
        yield return null;
    }
    OnLobbyButtonClicked();
}

public void OnLobbyButtonClicked()
{
    StopAllCoroutines();
    if (PhotonNetwork.IsMasterClient)
        RoomSceneTransition.LoadLevelForRoom(SceneNames.GameLobby); // 방 재개방은 대기실의 RoundStateResetter가 한다(§26.3)
}
```

카운트다운이 끝났을 때 방장이 아니면 아무것도 하지 않고 끝난다. 나중에 방장이 되어도 다시 시도하지 않는다.

### 3.2 수정

"복귀할 때가 됐다"를 상태로 남기고, 방장이 되는 순간에도 시도한다. 새 Room Prop 없이 이 클래스 안에서 끝난다.

```csharp
    private bool returnDue;       // 이 화면의 카운트다운이 끝났거나 버튼을 눌렀다
    private bool returnRequested; // 방장으로서 대기실 이동을 이미 요청했다

    private IEnumerator AutoReturnCountdown()
    {
        float remaining = autoReturnDelay;
        while (remaining > 0f)
        {
            if (lobbyButtonCountdownText != null)
                lobbyButtonCountdownText.text = string.Format(lobbyCountdownFormat, Mathf.CeilToInt(remaining));
            remaining -= Time.deltaTime;
            yield return null;
        }
        OnLobbyButtonClicked();
    }

    public void OnLobbyButtonClicked()
    {
        StopAllCoroutines();
        returnDue = true;
        TryReturnToLobby();
    }

    // 결과 화면을 본 사람 중 "복귀할 때가 된" 사람이 방장이면 옮긴다. 방장이 나가면 새 방장이 이어서 옮긴다(research.md V-02).
    private void TryReturnToLobby()
    {
        if (!returnDue || returnRequested || !PhotonNetwork.IsMasterClient) return;
        returnRequested = true;
        RoomSceneTransition.LoadLevelForRoom(SceneNames.GameLobby); // 방 재개방은 대기실의 RoundStateResetter가 한다(§26.3)
    }

    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        returnRequested = false; // 이전 방장의 요청이 끝나지 않았을 수 있다 — 아직 이 씬이면 다시 요청한다
        TryReturnToLobby();
    }
```

- `RoomSceneTransition.LoadLevelForRoom`은 로드 중이면 미뤘다가 이어 간다(`TickDeferred`). 이전 방장이 이미 이동을 시작했다면 방 씬(`curScn`)이 바뀌어 `RoomSceneFollower`가 따라가고, 이 컴포넌트는 씬과 함께 사라진다. 두 번 부르는 일은 `IsBusy`가 막는다.
- `using Photon.Realtime;`은 이미 있다(`Player` 사용 중).

### 3.3 결과 ✅ (2026-11-23)
- `ResultScreenController`에 `returnDue`·`returnRequested`·`TryReturnToLobby`·`OnMasterClientSwitched` 추가(버튼 `OnLobbyButtonClicked` 이름·공개 유지).
- 컴파일 오류 0, Console 오류·경고 0(재컴파일 때 PUN 안내 1건은 무관).
- Play Mode(CandyForest, 오프라인): (A) 결과(`EscapeEnded`)를 쓰자 약 13초 뒤 `GameLobbyScene`으로 자동 복귀. (B) 카운트다운이 끝난 상태(`returnDue=true`)에서 `OnMasterClientSwitched`를 부르자 즉시 대기실로 이동.
- 남은 것: 2~3대 멀티(카운트다운 끝난 뒤 방장 나가기) — 사용자.

### 3.4 확인·영향
- 2~3대: (1) 평소처럼 12초 뒤 모두 대기실로 간다. (2) 방장 아닌 쪽 카운트다운이 끝난 뒤 방장이 나간다 → 남은 사람이 곧바로 대기실로 간다. (3) 결과 화면 중 방장이 바뀌기만 한다(나가지 않음) → 두 번 로드되지 않는다.
- 영향: 이 파일만. 버튼(`OnLobbyButtonClicked`)은 프리팹에 연결돼 있으므로 이름·공개 범위를 바꾸지 않는다.

---

## 4. P3 — V-05 되살린 로드 동안 메시지 큐

### 4.1 원인 (PUN 원문)

```csharp
// Photon/PhotonUnityNetworking/Code/PhotonNetwork.cs 3057-3072
public static void LoadLevel(string levelName)
{
    ...
    PhotonNetwork.IsMessageQueueRunning = false;
    loadingLevelAndPausedNetwork = true;
    _AsyncLevelLoadingOperation = SceneManager.LoadSceneAsync(levelName, LoadSceneMode.Single);
}

// PhotonNetworkPart.cs 1468-1475 (씬이 열릴 때)
internal static void NewSceneLoaded()
{
    if (loadingLevelAndPausedNetwork)
    {
        _AsyncLevelLoadingOperation = null;
        loadingLevelAndPausedNetwork = false;
        PhotonNetwork.IsMessageQueueRunning = true;
    }
    ...
```

`PunSceneLoad.Load`·`RescueCancelled`가 취소된 옛 로드 A를 되살리면, A가 새 로드 B보다 먼저 열린다. 그 순간 PUN은 큐를 켜고 `_AsyncLevelLoadingOperation`(B)을 null로 만든다. 결과는 둘이다.
1. B가 열릴 때까지 들어오는 메시지(새 씬용 `Instantiate`·RPC)를 A에서 처리한다.
2. `PunSceneLoad.IsBusy`(`Current != null && !isDone`)가 B 로드 중인데 `false`가 되어, `RoomSceneTransition`의 미루기와 `GameStartAuthority`의 "씬 이동 중" 거절이 뚫린다.

`GameManager.Start:49`·`PlayerSpawner.SpawnLocalPlayer:78`의 무조건 켜기는 A의 `Start`에서 이것을 한 번 더 한다.

### 4.2 수정

**(1) `Core/PunSceneLoad.cs` — 마지막으로 부른 로드를 우리가 들고 있는다.**

```csharp
    private static AsyncOperation newest;   // 마지막 LoadLevel의 로드 — PUN이 참조를 버려도(NewSceneLoaded) 끝날 때까지 들고 있다
    private static bool holdingQueue;       // 되살린 옛 씬이 먼저 열려 큐를 우리가 멈춰 두었다

    public static int QueueHoldCount { get; private set; } // 시험·로그용

    public static bool IsBusy
    {
        get
        {
            if (newest != null && !newest.isDone) return true; // PUN이 참조를 버린 새 로드도 진행 중이면 바쁘다(V-05)
            if (OperationField == null)
            {
                float p = PhotonNetwork.LevelLoadingProgress;
                return p > 0f && p < 1f;
            }
            AsyncOperation op = Current;
            return op != null && !op.isDone;
        }
    }

    public static void Load(string sceneName)
    {
        AsyncOperation before = Current;
        Application.backgroundLoadingPriority = ThreadPriority.High;
        PhotonNetwork.LoadLevel(sceneName);
        newest = Current;
        if (before != null && !before.isDone && !before.allowSceneActivation)
        {
            before.allowSceneActivation = true;
            RescueCount++;
            Debug.LogWarning($"[RoomSync] PUN cancelled an unfinished scene load while loading '{sceneName}' — let it finish so later loads are not blocked.");
        }
    }

    // 매 프레임(RoomSceneFollower, PUN이 메시지를 처리하는 LateUpdate보다 먼저): 새 로드가 끝나지 않았는데 PUN이 그 참조를 버렸으면
    // (되살린 옛 씬이 먼저 열림) 큐를 다시 멈춘다. 새 로드가 끝나면 켠다 — 그때는 PUN이 스스로 켜지 않는다(이미 플래그를 썼다).
    public static void HoldQueueForNewestLoad()
    {
        if (newest == null) return;
        if (newest.isDone)
        {
            newest = null;
            if (!holdingQueue) return;
            holdingQueue = false;
            PhotonNetwork.IsMessageQueueRunning = true;
            RoomSyncLog.Note("Newest scene load finished — message queue resumed.");
            return;
        }
        if (ReferenceEquals(newest, Current)) return; // 평소: PUN이 로드를 들고 큐를 멈춰 두었다
        if (!PhotonNetwork.IsMessageQueueRunning) return;
        PhotonNetwork.IsMessageQueueRunning = false;
        if (!holdingQueue) { holdingQueue = true; QueueHoldCount++; RoomSyncLog.Note("A rescued old scene opened first — holding the message queue until the newest load finishes."); }
    }
```

`RescueCancelled`에서 `watched`를 새 로드로 바꾸는 곳도 같은 원리로 `newest`를 갱신한다(`watched = inRoom ? op : null;` 다음 줄에 `if (inRoom && op != null) newest = op;`). 방을 나가면 `newest`·`holdingQueue`를 비운다(`RoomSceneFollower`의 방 상태 검사에서 `PunSceneLoad.Reset()` 호출).

**(2) `Core/RoomSceneFollower.cs` — 매 프레임 먼저 부른다.**

```csharp
[DefaultExecutionOrder(-1000)] // 씬의 Start(큐를 켜던 코드)보다는 늦고, PUN의 LateUpdate 메시지 처리보다 먼저
public class RoomSceneFollower : MonoBehaviourPunCallbacks
{
    ...
    private void Update()
    {
        PunSceneLoad.HoldQueueForNewestLoad(); // V-05 — 0.25초 주기 앞에서 매 프레임
        float now = Time.realtimeSinceStartup;
        if (now < nextTick) return;
        ...
```

`RestoreQueueIfStuck`는 `loading`(`IsBusy`)일 때 손대지 않으므로, 잡아 둔 큐를 3초 뒤에 풀어 버리지 않는다.

**(3) 강제 켜기 2곳 삭제.**

```csharp
// GameManager/GameManager.cs 46-54
private void Start()
{
    Time.timeScale = 1.0f; // 일시정지 풀어주기
    // (삭제) PhotonNetwork.IsMessageQueueRunning = true; — 큐는 PUN(NewSceneLoaded)과 RoomSceneFollower가 관리한다(V-05)
    StartCoroutine(SendConnectedMessageWhenInRoom());
}

// GameManager/PlayerSpawner.cs 76-78
// (삭제) PhotonNetwork.IsMessageQueueRunning = true;
```

`RoomExitController.cs:32,50`(방을 떠날 때)·`RegionMove.cs:52`(지역 이동)·`RoomSceneFollower.cs:124`(멈춤 복구)는 남긴다 — 방을 떠나거나 복구하는 경로라 씬 사이 메시지 문제가 없다.

### 4.3 결과 ✅ (2026-11-23)
- 계획과 다르게 한 점: 평소 로드에서도 씬이 열린 직후 한 프레임은 `isDone`이 false일 수 있어, **"취소된 로드를 실제로 되살렸고 그 옛 로드가 먼저 끝났을 때"만** 큐를 잡도록 좁혔다(`rescued`·`newest` 쌍, `Track`). PUN 자동 동기화가 새 로드를 시작한 경우(`RescueCancelled`)도 추적한다. `MaxHoldSeconds` 30초 안전 해제, `RoomSceneFollower.OnLeftRoom` → `PunSceneLoad.Reset`.
- `GameManager.Start`·`PlayerSpawner.SpawnLocalPlayer`의 강제 켜기 삭제. `RoomSceneFollower`에 `[DefaultExecutionOrder(-1000)]` + 매 프레임 `HoldQueueForNewestLoad`.
- 컴파일 오류 0. EditMode: `Audit11Tests`(새 `MessageQueue_OnlyResumedByAllowedFiles` 포함)·`RoomSyncTests`·`Request1031Tests` 24/24.
- Play Mode(오프라인): (1) 맵 → 대기실 평소 이동: 큐 잡기 0회, 큐 켜짐. (2) 같은 프레임에 맵 → 대기실 두 번 로드(`AutomaticallySyncScene` 실행 중만 켬): 되살리기 1회 → 로그 순서 "옛 씬(CandyForest) 먼저 열림 — 큐 잡음" → "새 로드 끝남 — 큐 다시 켬", 최종 씬 대기실, 큐 켜짐·잡기 해제.
- 관찰(이번 범위 밖): 되살린 옛 씬이 맵이면 그 짧은 동안 맵 씬의 `PlayerSpawner`가 캐릭터를 만들 수 있다(큐와 무관한 `PhotonNetwork.Instantiate`). 씬과 함께 사라지지만 다른 화면에 생성 이벤트가 갈 수 있어, 멀티 확인 때 함께 본다.
- 남은 것: 2대 멀티(§46 후속 재현 — 대기실 로드 중 시작) — 사용자.

### 4.4 시험·확인
- EditMode: `PunSceneLoad.IsBusy`가 리플렉션 필드를 쓰는지 확인하는 기존 시험(`Sources_AllSceneLoadsGoThroughPunSceneLoad`)을 돌린다. 새 시험으로 "모든 `IsMessageQueueRunning = true`가 허용 목록 파일 안에만 있다"를 소스 검사로 강제한다(기존 `BuildSceneTests`와 같은 방식).
- Play Mode(오프라인): 대기실 ↔ 맵을 오가며 `[RoomSync]` 로그와 캐릭터 생성이 정상인지 본다.
- 2대: §46 후속 재현(대기실 로드 중 방장이 시작) → `QueueHoldCount`가 오르고, 사라질 씬에서 `Instantiate` 로그가 나오지 않으며, 새 씬에서 캐릭터가 한 번만 생기는지 본다.
- 위험: 큐를 잡아 둔 채 새 로드가 끝나지 않으면 메시지가 멈춘다. 그래서 `newest.isDone`이 되면 반드시 풀고, 방을 나가면 비운다. 예외 경로를 막는 안전장치로 "잡은 지 30초 넘으면 풀고 경고"를 둔다.

---

## 5. P4 — V-03 `NetJumpProbe` 할당 없애기

### 5.1 현재 코드 (`Dev/NetJumpProbe.cs` 60-77, 94-108)

```csharp
Check(c.gameObject.transform, $"{c.Role} actor {c.View.OwnerActorNr}", Describe(c));
...
else if (v != null && v.isActiveAndEnabled) Check(v.transform, $"AI {v.Id}", m != null ? $"route rev {m.Routes.Revision}" : "-");
...
private void Check(Transform t, string who, string why)
```

문자열은 경고를 낼 때만 쓰이는데 매 프레임 미리 만든다.

### 5.2 수정 — 대상을 넘기고, 경고할 때만 문자열을 만든다

```csharp
            Check(c.gameObject.transform, c, null);
        ...
            else if (v != null && v.isActiveAndEnabled) Check(v.transform, null, v);

    private void Check(Transform t, IGameCharacter character, DecoyView decoy)
    {
        if (!firstSeen.TryGetValue(t, out float born)) firstSeen[t] = born = Time.unscaledTime;
        if (last.TryGetValue(t, out Vector3 p) && Time.unscaledTime - born >= SpawnGrace)
        {
            float moved = Vector3.Distance(p, t.position);
            if (moved > JumpMeters + MaxLegitSpeed * Time.unscaledDeltaTime)
            {
                JumpCount++;
                Debug.LogWarning($"[NetJump] {Who(character, decoy)} jumped {moved:F1} m in one frame ({Why(character)}, frame {Time.unscaledDeltaTime * 1000f:F0} ms, " +
                                 $"master {PhotonNetwork.MasterClient?.ActorNumber}, ping {PhotonNetwork.GetPing()} ms)");
            }
        }
        last[t] = t.position;
    }

    private static string Who(IGameCharacter c, DecoyView d) => c != null ? $"{c.Role} actor {c.View.OwnerActorNr}" : $"AI {d.Id}";

    private static string Why(IGameCharacter c)
    {
        if (c != null) return Describe(c);
        EscapeManager m = EscapeManager.Instance;
        return m != null ? $"route rev {m.Routes.Revision}" : "-";
    }
```

- 로그 내용은 지금과 같다.
- 1초마다 하는 `FindObjectsByType<DecoyView>`는 그대로 둔다(초당 1번, 영향 작음). P6에서 `DecoyPresenter` 목록 접근자를 만들면 그것으로 바꾼다.
- **Q2**: 진단 도구를 정식 빌드에서도 켜 둘지 정한다. 권장은 **유지**다 — §73 원인을 실제 플레이어 로그로 찾았다. 끄기로 하면 각 `Bootstrap`에 `if (!(Application.isEditor || Debug.isDebugBuild)) return;`을 넣고, `StallWatch.Mark`·`LoadTiming.Mark`는 인스턴스가 없으면 바로 돌아오게 한다(게임 코드의 호출 16곳은 그대로 둔다 — V-18과 분리).

### 5.3 결과 ✅ (2026-11-23)
- `Check(Transform, IGameCharacter, DecoyView)` + `Who`·`Why`로 바꿔 경고할 때만 문자열을 만든다. 진단 도구는 정식 빌드에서도 켜 둔다(Q2).
- 컴파일 오류 0. Play Mode(CandyForest, 오프라인, AI 10마리): `LateUpdate` 3,000번 호출의 메모리 증가 0 B / 12 KB(호출당 평균 4 B 이하 — 리플렉션 호출 잡음), 같은 조건에서 예전 방식 문자열은 프레임당 226 B(AI 70마리면 약 1.6 KB).
- AI 하나를 한 프레임에 10 m 옮기자 `[NetJump] AI 10 jumped 10.0 m in one frame (route rev 41, …)` — 예전과 같은 문구.
- (측정 메모: 이 Mono 런타임에서는 `GC.GetAllocatedBytesForCurrentThread`가 0만 돌려줘 `GC.GetTotalMemory` 차이로 쟀다.)

### 5.4 확인
- 프로파일러(개발 빌드 또는 에디터 Play Mode, AI가 많은 맵): `NetJumpProbe.LateUpdate`의 GC Alloc이 0 B/프레임인지 본다.
- 순간이동 재현(F9 네트워크 흉내)으로 `[NetJump]` 경고 문구가 전과 같은지 본다.

---

## 6. P5 — 작은 정합성 고침 4건

### 6.1 V-11 같은 쿠키 이중 확정 (`Monster/GrabKillAuthority.cs`)

현재(55):
```csharp
bool alive = !RoomState.IsBroken(victim) && !RoomState.IsMonster(victim.ActorNumber);
```
`IsBroken`은 캐시를 읽는다. 방장이 방금 쓴 `HitCount`는 서버가 되돌려 줄 때까지 캐시에 없다(PUN 기본 `BroadcastPropsChangeToAll`).

수정:
```csharp
    private static readonly HashSet<int> confirmedVictims = new HashSet<int>(); // 이번 씬에서 확정한 피해자(캐시 반영 전 이중 확정 방지 — V-11)

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        lastConfirmAt.Clear();
        catches.Clear();
        confirmedVictims.Clear();
    }
    ...
        bool alive = !RoomState.IsBroken(victim) && !confirmedVictims.Contains(victim.ActorNumber) && !RoomState.IsMonster(victim.ActorNumber);
    ...
        lastConfirmAt[monsterActor] = Time.time;
        confirmedVictims.Add(victim.ActorNumber);
        AuthorityProps.SetPlayer(victim, new Hashtable { { NetKeys.HitCount, 2 }, { NetKeys.DeathCause, (int)DeathCause.Monster } });
```
방장이 바뀌면 새 방장의 집합은 비어 있지만, 그때는 캐시가 이미 반영돼 있다.

### 6.2 V-12 문 대기 쓰기 (`Environment/InteractableDoor.cs`)

현재(32): `private static readonly Hashtable masterPendingWrites = new Hashtable();` — 방장 교체·`DoorStates` null 갱신 때만 비운다.

수정(`GrabKillAuthority`와 같은 방식):
```csharp
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ClearPendingOnSceneLoad()
    {
        SceneManager.sceneLoaded -= OnAnySceneLoaded;
        SceneManager.sceneLoaded += OnAnySceneLoaded;
    }

    private static void OnAnySceneLoaded(Scene scene, LoadSceneMode mode) => masterPendingWrites.Clear(); // 씬이 바뀌면 이전 맵의 대기 쓰기를 버린다(V-12)
```
`using UnityEngine.SceneManagement;`을 추가한다.

### 6.3 V-15 투척 이중 결론 (`Escape/ToolHitReceiver.cs`)

현재(31-34): 투척 결론(`d[7]` = 투척 번호)을 받으면 매번 효과를 적용한다.

수정:
```csharp
    private static readonly HashSet<int> finishedProjectiles = new HashSet<int>(); // 이번 씬에서 끝난 투척 번호(방장 교체 때 두 번 끝남 — V-15)

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ClearOnSceneLoad()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => finishedProjectiles.Clear(); // ProjectileSystem 번호는 씬마다 1부터

    public static void Handle(object data)
    {
        ...
        if (d.Length > 7 && d[7] is int projectileId)
        {
            if (!finishedProjectiles.Add(projectileId)) return;
            if (ProjectileSystem.Instance != null) ProjectileSystem.Instance.OnFinished(projectileId, point);
            Apply(item, targets, point, color, hitAt, knock);
```
방장 쪽 부수 효과(`BazookaExplode`의 사망·파괴)는 이전 방장이 이미 썼다면 같은 값이라 무해하다. 파괴가 한 번 더 맞는 경우만 남는데, 드물어서 받아들인다.

### 6.4 V-19 시작 권한 정적 값 (`Lobby/GameStartAuthority.cs`)

현재: `lastStartTime`(20)·`pendingRequester`(26)가 방을 나가도 남는다.

수정(`MasterRequestResend.Watcher`와 같은 방식):
```csharp
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void WatchRoomLeave() => PhotonNetwork.AddCallbackTarget(new RoomLeaveWatcher());

    // 방을 나가면 이 방의 시작 기록을 버린다(V-19). 같은 맵 피하기(lastMap)는 남긴다 — Q3.
    private sealed class RoomLeaveWatcher : IMatchmakingCallbacks
    {
        public void OnLeftRoom()
        {
            lastStartTime = float.NegativeInfinity;
            pendingRequester = -1;
            pendingUntil = float.NegativeInfinity;
        }
        public void OnFriendListUpdate(List<FriendInfo> friendList) { }
        public void OnCreatedRoom() { }
        public void OnCreateRoomFailed(short returnCode, string message) { }
        public void OnJoinedRoom() { }
        public void OnJoinRoomFailed(short returnCode, string message) { }
        public void OnJoinRandomFailed(short returnCode, string message) { }
    }
```

### 6.5 결과 ✅ (2026-11-23)
- V-11 `GrabKillAuthority.confirmedVictims`(씬 로드 때 비움), V-12 `InteractableDoor` 씬 로드 때 `masterPendingWrites` 비움, V-15 `ToolHitReceiver.finishedProjectiles`(씬 로드 때 비움, `IsFinishedProjectile`), V-19 `GameStartAuthority.RoomLeaveWatcher`(시작 시각·대기 요청만 초기화, `lastMap` 유지 — Q3).
- 컴파일 오류 0. EditMode 새 시험: `DoorPendingWrites_ClearedOnSceneLoad`, `GameStart_RoomLeaveClearsStartRecord`, `GrabKill_ChecksConfirmedVictims`(소스 확인) 통과. (계획서의 `System.Collections.Hashtable` 캐스트는 Photon `Hashtable`이라 `IDictionary`로 고쳐 씀.)
- Play Mode(CandyForest, 오프라인): 같은 투척 번호(9001)로 물풍선 결론을 두 번 넣자 두 번째는 새 효과 오브젝트 0개(무시됨). 맵 로드 직후 문 대기 쓰기 0건.
- 남은 것: V-11은 괴물 2명이 필요해 2대 이상 멀티 — 사용자.

### 6.6 시험 (`Audit11Tests.cs`)
- V-11: `GrabKillAuthority`는 Photon 상태에 묶여 있어 단위 시험이 어렵다. 소스 검사로 "`alive` 판정이 `confirmedVictims`를 본다"를 확인하고, Play Mode에서 괴물 2명(오프라인은 1명이라 2대 필요)으로 확인한다.
- V-15: `ToolHitReceiver.Handle`에 같은 투척 번호를 두 번 넣어 두 번째가 무시되는지(효과 적용 횟수) 확인한다 — 오프라인 방에서 가능.

---

## 7. P6 — V-13·V-14 매 호출 검색 제거

### 7.1 V-13 스폰 지점 (`Core/SceneSpawnPoints.cs`)

현재: `GameObject.Find(spawnPointName)`을 부를 때마다 한다. `EscapeManager.cs:815,822`(`FallbackDropPoint`·`IsNearCookieSpawn`)도 각자 찾는다. 후자는 방장의 `EscapeAuthority.JudgeSkyFall:335`에서 0.2초마다 쿠키 수만큼 불린다.

수정 — 씬당 한 번 찾아 캐시한다.
```csharp
public static class SceneSpawnPoints
{
    public const string Cookie = "PlayerSpawnPos";
    public const string Monster = "MonsterSpawnPos";

    private static int cachedScene = -1;
    private static readonly Dictionary<string, Transform> cache = new Dictionary<string, Transform>();

    // 스폰 지점은 씬에 고정이라 씬마다 한 번만 찾는다(research.md V-13).
    public static Transform Find(string name)
    {
        int scene = SceneManager.GetActiveScene().handle;
        if (scene != cachedScene) { cache.Clear(); cachedScene = scene; }
        if (cache.TryGetValue(name, out Transform t) && t != null) return t;
        GameObject go = GameObject.Find(name);
        t = go != null ? go.transform : null;
        if (t != null) cache[name] = t;
        return t;
    }

    public static bool TryFindClearPosition(string spawnPointName, float range, out Vector3 position)
    {
        Transform spawnPoint = Find(spawnPointName);
        ...
```
바꿀 곳: `EscapeManager.cs:770,815,822`, `GiantBrain.cs:650`, `PlayerSpawner.cs:51,69`, `MonsterJoinController.cs:28` → `SceneSpawnPoints.Find(...)`. `PlayerSpawner`의 사분면 지점(`Spawn_Cookie_Q1~4`)도 같은 함수로 찾는다.

### 7.2 V-14 녹음기 조준 (`Escape/ToolUser.cs:125-140`)

현재: 녹음기를 든 동안 매 프레임 `FindObjectsByType<DecoyView>`.

수정 — `DecoyPresenter`가 이미 가진 사전을 읽는다.
```csharp
// Escape/DecoyPresenter.cs
    public Dictionary<int, DecoyView>.ValueCollection Views => views.Values; // 할당 없이 순회(V-14)

// Escape/ToolUser.cs
    private DecoyPresenter decoys;
    ...
        if (decoys == null && manager != null) decoys = manager.GetComponent<DecoyPresenter>();
        if (decoys == null) return null;
        foreach (DecoyView v in decoys.Views)
        {
            if (v == null) continue;
            ...
```
`NetJumpProbe`의 1초 검색도 같은 접근자로 바꾼다(P4와 묶음). 같은 묶음에서 `EscapeAuthority.ApplyDecoyHits:1856`의 `manager.GetComponent<DecoyBrain>()`를 `DecoyBrain.Instance`로 바꾼다.

---

### 7.3 결과 ✅ (2026-11-23)
- V-13 `SceneSpawnPoints.Find`(씬 핸들별 캐시, 없는 지점도 기억, 파괴되면 다시 찾음). 바꾼 곳: `EscapeManager` 3곳·`GiantBrain`·`PlayerSpawner` 2곳·`MonsterJoinController`·`SceneSpawnPoints.TryFindClearPosition`. 새 소스 시험 `GameObjectFind_OnlyInSceneSpawnPoints` 통과(런타임 `GameObject.Find`는 이 파일에만).
- V-14 `DecoyPresenter.Views` + `ToolUser.PickOwnDecoy`가 그 목록을 씀, `EscapeAuthority.ApplyDecoyHits`는 `DecoyBrain.Instance`. `NetJumpProbe`의 1초 주기 검색은 그대로 뒀다(초당 1회 — 목록 복사가 오히려 할당이 됨).
- Play Mode(CandyForest, 오프라인): 쿠키가 사분면 시작 자리에 생성됨, `Find` 두 번이 같은 객체, `IsNearCookieSpawn`·`FallbackDropPoint` 정상, 없는 이름은 null. AI 목록 10 = 씬의 `DecoyView` 10, 쿠키를 AI 옆에 두고 조준하자 그 AI(1번)를 고름. Console 경고는 시험용 순간이동에 대한 `[NetGuard]` 1건(정상 반응).

## 8. P7 — V-04 바주카·밟기 보호 규칙 (Q1: 보호 적용, 밟기 포함, 기절도 막음)

### 8.1 현재 코드 (`Escape/EscapeAuthority.cs` 777-790)

```csharp
GiantBrain.CollectTargets(blastPeople);
int kills = 0;
foreach (IGameCharacter c in blastPeople)
{
    if (c.Role == CharacterRole.Monster) continue;
    Vector3 body = c.gameObject.transform.position + Vector3.up * 0.9f;
    BazookaRules.Effect e = BazookaRules.EffectAt(Vector3.Distance(at, body), Blocked(at, body));
    if (e == BazookaRules.Effect.Kill)
    {
        AuthorityProps.SetPlayer(c.View.Owner, new Hashtable { { NetKeys.HitCount, 2 }, { NetKeys.DeathCause, (int)DeathCause.Bazooka } });
        kills++;
    }
    else if (e == BazookaRules.Effect.Stun) stunned.Add(c.View.ViewID);
}
```

잡기(`GrabKillAuthority.cs:56-62`)는 `EscapeManager.IsVehicleProtected`와 `cookie.IsDodgeInvulnerable`이면 거절한다. 바주카는 둘 다 보지 않는다.

### 8.2 수정안(보호가 맞다고 정하면)

```csharp
// Escape/KillRules.cs (새 파일) — 잡기·바주카가 함께 쓰는 "지금 해칠 수 없는가"
public static class KillRules
{
    public static bool IsShielded(IGameCharacter c)
    {
        if (c == null || c.View == null || c.View.Owner == null) return true;
        int actor = c.View.Owner.ActorNumber;
        if (EscapeManager.HasLeftMap(actor) || EscapeManager.IsVehicleProtected(actor)) return true;
        return c is HideOrSeekPlayer cookie && cookie.IsDodgeInvulnerable;
    }
}

// EscapeAuthority.BazookaExplode
    if (c.Role == CharacterRole.Monster || KillRules.IsShielded(c)) continue; // 보호 중이면 처치도 기절도 없음(V-04)

// GrabKillAuthority.TryConfirm — 같은 규칙으로 바꾼다(지금 동작과 같음, 판정 한 곳으로)
    bool onMap = !EscapeManager.HasLeftMap(victim.ActorNumber) && !EscapeManager.IsVehicleProtected(victim.ActorNumber);
```
거대 괴물 밟기에도 같은 규칙을 쓴다(Q1 결정). `Escape/Giant/GiantBrain.cs` `Judge`(558-580):

```csharp
        foreach (IGameCharacter c in targets)
        {
            Vector3 p = c.gameObject.transform.position;
            if (!GiantRules.InStompBody(GiantRules.BodyOfStomp(center, state.Yaw), p)) continue;
            if (KillRules.IsShielded(c)) // 호박 마차 안·대포 비행·회피 중은 밟혀도 산다(V-04, Q1)
            {
                Debug.Log($"[Giant] Actor {c.View.Owner.ActorNumber} was shielded (vehicle or dodge).");
                continue;
            }
            if (GiantDestruction.IsProtected(p, Units, out DestructibleUnit shelter))
            ...
```
- 몸통 밟기(`TryBodyStomp`, 495-512)가 고르는 대상에서도 보호 중인 사람을 뺀다 — 그렇지 않으면 거대 괴물이 마차 앞에서 헛밟기를 반복한다.
- `IsShielded`는 괴물에게도 적용된다(괴물은 탈것·회피가 없어 늘 `false` — 동작 변화 없음). 탈출한 사람은 `CollectTargets`가 이미 뺀다.
- 기절도 막는다: 바주카는 `continue`로 처치·기절 판정 앞에서 건너뛴다. 밟기에는 기절이 없다.
- 확인(오프라인 Play Mode, 거대 괴물·스파이 켬): 호박 마차를 타고 문이 닫힌 뒤, 콜라 대포로 날아가는 중, 회피 중에 바주카와 밟기를 각각 맞는다 → 처치·기절 없음 로그. 보호가 풀린 뒤에는 평소처럼 맞는다.

---

### 8.3 결과 ✅ (2026-11-23)
- 새 `Escape/KillRules.cs`: `IsShielded`(탈출함·`IsVehicleProtected`·회피 무적), `IsDecoyShielded`(하늘 대포 비행 중인 AI — `DecoyCatch`와 같은 기준, 계획에 더한 것).
- 적용: `EscapeAuthority.BazookaExplode`(사람 — 처치·기절 모두 건너뜀, AI 비행 중 건너뜀), `GiantBrain.Judge`(밟기 판정, 로그 `[Giant] … was shielded`), `GiantBrain.TryBodyStomp`(보호 중인 사람은 몸통 밟기 대상에서 뺌). `GrabKillAuthority`는 그대로 뒀다 — 같은 조건을 이미 따로 검사하며, 거절 이유(회피/탈것)를 구분해 로그를 남기므로 묶지 않았다.
- 컴파일 오류 0. EditMode `BazookaAndStomp_UseKillRules` 통과(`Audit11Tests` 7/7).
- Play Mode(CandyForest, 오프라인, 사냥 단계): 바주카 (A) 회피 중 1 m — 처치·기절 0, (B) 호박 마차 보호 중(문 닫힘 뒤) 1 m — 처치·기절 0, (C) 보호 없음 4.5 m — 기절 대상에 포함·처치 없음. 밟기 (D) 회피 중 — `shielded` 로그, 처치 없음, (E) 보호 없음 — 쓰러짐(`DeathCause.Giant`). Console 오류·경고 0.
- 확인하지 못한 것: 하늘 대포 비행 중인 AI(Heaven Of Bakery 맵 전용) — 멀티 확인 때 함께.

## 9. P8 — V-16 죽은 코드 정리

지울 것(참조 0 · 씬·프리팹 배치 0을 확인함):

| 파일:줄 | 지울 것 | 메모 |
|---|---|---|
| `Escape/EscapeAuthority.cs:1510-1528` | `SearchBomb(int, Vector3)` | `case EscapeOp.SearchBomb`(614)는 남긴다 — 옛 클라이언트 요청을 무시하는 자리. enum 값 24도 남긴다(번호 재사용 금지) |
| `Escape/EscapeAuthority.cs:117,183` | `kitCount`·`spyExtras` 계산과 `_ = …` | 118-175줄 주석 블록도 함께(옛 배치 — 기록은 `Request1009Plan.md`에 있다) |
| `Escape/SkateVisual.cs` | 파일 전체 + `.meta` | `SkateFeetView`가 대신. 삭제 전 `_CleanupBackup/2026-11-23/`로 옮긴다(§47과 같은 방식) |
| `Unit/HideOrSeekPlayer.cs:72-81` | `TeleportAfter`·`TeleportRoutine` | |
| `Escape/StunReceiver.cs:63` | `Jail` | 감옥 풍선 흔적 |
| `Escape/EscapeNet.cs:3-6` | `EscapeNet` 클래스 | 파일의 enum·구조체는 남긴다 |
| `GameManager/RoomSettingsMenu.cs:76` | `CurrentMinutes` | |
| 9.2절 접근자들 | `PlayMusic`, `PickOutput`, `SearchBombHeld`, `CameraRotateReleased`, `DeferredScene`, `HideSettingRow`, `itemsCleared`, `MissColor`, `ModelVisible`, `IsNearMaterialBuilding`, `PendingRequestCount`, `AdoptPending`, `CreatePassenger`, `LevelOf`, `Pooled`, `WaitedSeconds`, `HeadPosition`, `Stomping`, `Warping`, `ExitPoint`, `IsShowing`, `ShownVariant`, `GliderCatchHeight`, `PlateauMaterials`(접근자만), `TwoHandGrip.Solve`, `ClearRemote`, `WitchPresenter.GroundContact/MapCenter/StartPoint`(접근자만), `HasFocus`, `HasGrabAimTarget`, `IsLimbBone`, `LoadingOverlay.Showing`, `IsRunning`, `IsSwinging`, `IsThrowReady`, `HoldsThrowAim`, `SetHammerHold`, `BombBlastRadius`, `AgentCount` | 이름만 지운다. 바로 아래 필드는 내부에서 쓰는지 하나씩 다시 확인 |

**남길 것**: 직렬화 필드(`[SerializeField]`)와 그 값을 채우는 에디터 빌더가 있는 것 — `EscapeRecipeSO` 옛 필드(9차 결정 유지), `GameSettingsSO`의 마녀 시간 3필드와 접근자(Q4 — 그대로), `EscapeCatalogSO`의 클립 3개(V-25 — 에셋 값 확인 뒤 결정), **`Editor*` 시험 훅 전부(Q4 — 건드리지 않음)**, `Dev/` 진단·시험 도구(Q2).

확인: 지운 뒤 컴파일 0, EditMode 전체, `BuildSceneTests`, Play Mode 한 판.

---

### 9.1 결과 ✅ (2026-11-23)
- 지우기 전 다시 확인: 이름 참조 수(런타임+에디터+시험, 문자열 포함) 모두 선언 1회, 애니메이션 이벤트·UnityEvent(`functionName`·`m_MethodName`) 에셋 7,273개에서 0건.
- **지운 것(29파일)**: `EscapeAuthority.SearchBomb`·`BombBlastRadius`·`Initialize`의 `kitCount`·`spyExtras`와 주석 처리된 옛 상자 배치 54줄, `EscapeNet` 클래스(`EncodeSlot`, enum·구조체는 남김), `HideOrSeekPlayer.TeleportAfter`·`TeleportRoutine`·`IsRunning`, `StunReceiver.Jail`, `RoomSettingsMenu.CurrentMinutes`, `GameAudio.PlayMusic`, `PlayerInput.SearchBombHeld`·`CameraRotateReleased`, `RoomSceneTransition.DeferredScene`, `RoomState.HideSettingRow`, `BalloonAimPreview.MissColor`, `BazookaSkill.ModelVisible`, `EscapeManager.IsNearMaterialBuilding`, `EscapeVisuals.CreatePassenger`, `DestructionNet.LevelOf`, `GiantPatience.WaitedSeconds`, `GiantState.Stomping`·`Warping`, `SkateFeetView.IsShowing`, `SkyCannonSkin.ShownVariant`, `SubMapTheme.PlateauMaterials`(접근자만), `TwoHandGrip.Solve`, `VoiceStore.ClearRemote`, `WitchPresenter.GroundContact`·`MapCenter`·`StartPoint`(접근자만), `CharacterInteractor.HasFocus`, `MonsterController.HasGrabAimTarget`, `MonsterFirstPersonLimbs.IsLimbBone`, `PlayerActionPose.IsSwinging`·`IsThrowReady`·`HoldsThrowAim`·`SetHammerHold`, `DecoyBrain.AgentCount`.
- **옮긴 것**: `Escape/SkateVisual.cs`(+`.meta`) → 프로젝트 루트 `_CleanupBackup/2026-11-23/Assets/02. Scripts/Escape/`(§47과 같은 방식, 되돌릴 수 있음).
- **남긴 것**: 시험·로그용이라고 주석에 적힌 것(`SoundSettingsPanel.PickOutput`, `EscapeManager.PendingRequestCount`·`AdoptPending`, `FracturePlayer.Pooled`, `LoadingOverlay.Showing`), `Editor*` 시험 훅·`Dev/` 도구(Q4), 마녀 시간 설정(Q4), 직렬화 필드, `EscapeCatalogSO` 클립·`PassengerModel` 접근자(SO 데이터). 지웠다가 되살린 것: `MonsterCloset.ExitPoint`·`GiantPresenter.HeadPosition` — 지우면 필드(`exit`·`head`)가 "할당만 되고 읽히지 않음"이 되므로.
- **확인 필요(규칙 미구현 가능성)**: `SkyFallRules.GliderCatchHeight`(활공 중 이 높이 아래에서만 술래가 잡을 수 있다) — 이 규칙을 쓰는 코드가 없다. 지우지 않았다.
- 컴파일 오류·경고 0. EditMode 전체: 실패는 P6 뒤와 같은 에셋 값 시험 2개뿐. Play Mode(CandyForest, 오프라인 한 판 — 준비·사냥·마녀 시간·거대 괴물 밟기) Console 0건.

## 10. P9 — V-07 상태 크기 측정(수정 없음)

Play Mode(오프라인, 스파이 켬)에서 읽기 전용 `execute_code`로 잰다.

```csharp
var m = EscapeManager.Instance;
return m == null || m.State == null ? "no state"
    : $"bytes={m.State.Encode().Length} items={m.State.Items.Count} decoys={m.State.Decoys.Count} rev={m.State.Revision}";
```

판 시작 직후, 상자 초기화 뒤(`ChestRules.Reset8Due` 또는 모두 열기), 8분 뒤에 기록한다. **4 KB를 넘으면** 다음 중 하나를 따로 계획한다: (a) 판 중간 `Gone` 아이템 압축(인덱스를 식별자로 쓰는 곳 전부 갱신 — research.md 13장 W-07 주의), (b) 수리 진행·사이렌 연타를 별도 Room Prop 키로 분리.

---

### 10.1 결과 ✅ (2026-11-23, 측정만 — 코드 변경 없음)
- Play Mode(CandyForest, 오프라인 1명): 판 시작 **810 B**(아이템 0·상자 8·AI 10). AI 1마리 **48 B**. 상자를 모두 채우고 리셋하는 것을 6번 되풀이하자 1,082 → 1,359 → 1,636 → 1,907 → 2,180 → 2,451 B — 아이템이 지워지지 않고 **한 개에 약 34 B씩 쌓인다**.
- 8인 방(괴물 1·스파이 1·쿠키 6) 계산: 상자 40(자리 40개 상한)·AI 70 → 시작 약 **3.8 KB**, 첫 리셋 뒤 약 **5.2 KB**, 리셋마다 약 +1.4 KB. 탈출구가 열리거나 마녀 시간이 되면 AI 몫(약 3.4 KB)이 빠진다.
- 판정: 4 KB를 넘는다 → 10장 (a)·(b) 중 하나를 **별도 계획**으로 한다(이번 범위에서는 고치지 않음). 우선 후보는 (a) 리셋 때 `Gone` 아이템 압축 — 판 중 크기가 늘지 않게 하는 쪽이 효과가 크다. 이 상태는 바뀔 때마다 7명에게 전체가 간다.

## 11. P10 — 구조 정리(별도 계획, ⏸ Q5)

동작을 바꾸지 않는 이동이라 범위가 넓다. 승인되면 따로 계획서를 쓴다. 지금 정해 둘 방향만 적는다.

| 대상 | 방향 | 먼저 할 일 |
|---|---|---|
| V-08 위치 기록 두 벌 | `EscapeAuthority.lastPositions`(액터 키)를 없애고 `PositionHistory`(ViewID 키)와 `CharacterRegistry.FindByOwner`로 읽는 `PositionOf(actor)` 하나로 | `IsNear`의 "기록 없으면 통과"(2109-2116)를 유지할지 결정 |
| V-09 큰 클래스 | `partial class EscapeAuthority`로 작업군별 파일 분리(아이템·건물·로켓·탈것·괴물 스킬·이동 감시), `EscapeManager` 지형 질의 → `EscapeGeometry` | 파일 이동만, 이름·직렬화 유지 |
| V-10 결합·런타임 조립 | `EscapeQuery`(정적·순수: `HasLeftMap`·`ActionsAllowed`·`IsRidingVehicle`), 항상 붙는 컴포넌트는 프리팹·씬에 미리 | 에디터 빌더가 씬을 다시 만들 때 함께 넣도록 |
| V-17 중복 | `VectorX.Flat`, `CharacterRegistry.Local/Monsters`, `GroundProbe`(NonAlloc), `ResourceAsset<T>`, `AnimatorUtil.FindClipLength`, `UiFactory.WhiteSprite` | 한 번에 하나씩, 바꾼 곳마다 시험 |
| V-18 `Dev` 역의존 | `Core/Diag.Mark`(얇은 층), 시험 덮어쓰기 값(`SpawnAsMonster`·`GiantOverride`) → `GameSettings` 시험 묶음 | Q2 결정 뒤 |

---

## 12. 결정이 필요한 질문

| # | 질문 | 권장 |
|---|---|---|
| Q1 | 바주카·밟기의 보호 규칙 | ✅ **결정: 보호 적용. 바주카 + 거대 괴물 밟기, 기절도 막음** |
| Q2 | 진단 도구를 정식 빌드에서도 켜 둘까? | ✅ **결정: 켜 둠** — `NetJumpProbe` 할당만 없앤다 |
| Q3 | 같은 맵 피하기(`lastMap` — 직전 판 맵을 빼고 다음 맵을 뽑음) | ✅ **결정: 지금 그대로**(방을 옮겨도 이어짐, 방장이 바뀌면 끊김) |
| Q4 | `Editor*` 시험 훅·마녀 시간 설정 3필드 | ✅ **결정: 둘 다 건드리지 않음** |
| Q5 | P10 구조 정리 | ✅ **결정: 나중에 따로**(이번에는 P1~P9) |

---

## 13. 작업 순서와 회귀 위험

1. **P0** 원문이 이 계획과 같은지 확인한다(줄 번호가 다르면 이 문서부터 고친다).
2. **P1 → P2 → P3** 순서로 하고, 단계마다 컴파일·Console·EditMode·Play Mode를 확인한다. P3은 씬 이동 전체에 영향이 있어 2대 시험 전까지 "확인 대기"로 둔다.
3. **P4~P6**은 서로 독립이라 한 번에 해도 된다.
4. **P7**은 Q1 결정 뒤.
5. **P8**은 마지막 정리 — 앞 단계에서 지운 것과 겹치지 않게 한다.
6. **P11** research.md 정정(0장 내용 — V-06 Info, V-05 원인, V-03 범위), 결과 기록, `Plan.md/README.md` 문서 목록 갱신.

| 단계 | 주의할 회귀 |
|---|---|
| P1 | 판정 창이 너무 짧으면 정상 밟기를 놓친다 → 창 2초, 오프라인 Play Mode로 첫 밟기 판정 확인 |
| P2 | 버튼은 프리팹이 `OnLobbyButtonClicked` 이름으로 부른다 → 이름·`public` 유지 |
| P3 | 큐를 잡은 채 풀지 못하면 판 전체가 멈춘다 → `isDone` 해제·방 나가기 초기화·30초 안전 해제, 2대 시험 필수 |
| P5 | `sceneLoaded` 정적 구독은 `-=` 후 `+=`(중복 방지) — 기존 `GrabKillAuthority` 패턴 그대로 |
| P6 | `SceneSpawnPoints` 캐시는 씬 핸들로 비운다 — 같은 씬을 다시 열면 핸들이 바뀌어 다시 찾는다 |
| P8 | 직렬화 필드를 지우면 에셋 값이 사라진다 → 접근자만 지우고 필드는 남긴다 |
