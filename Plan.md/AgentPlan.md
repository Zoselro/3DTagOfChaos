# AgentPlan — 담당자(하위 에이전트) 배치와 경계 설계 계획 (2026-12-01)

> **이 문서에 대해**
> - 목적: TagOfChaos를 **담당자 몇 명이 어떤 경계로** 맡아야 하는지 실제 코드로 정하고, 그 경계가 말로만이 아니라 **코드 구조로 지켜지도록** 객체지향 4특성(추상화·캡슐화·상속·다형성)에 맞춘 설계를 정한다.
> - 상태: ✅ **승인됨(2026-12-01)** — 담당자 상시 8명, 순서 1 → 2·3·5 → 4 → 6 → 7, 경계 지킴 장치 먼저. 0·0.5단계 끝남. 1단계부터는 단계마다 세부 계획을 다시 보여 주고 진행한다(`Claude.md`).
> - 새 세션 적용: `.claude/rules/03_Agents.md`가 이 문서를 가리키고, 담당자 정의(`.claude/agents/*.md`)·파일 배정(`.claude/agents/OWNERS`)·배정 도구(`tools/owners.py`)는 저장소에 있다. 이 저장소로 여는 모든 세션이 같은 배치를 쓴다(8장).
> - 경로는 따로 적지 않으면 `TagOfChaos/Assets/02. Scripts/` 기준, 줄 번호는 2026-12-01 작업 트리(`ac4eaf3b`) 기준이다. 근거 조사는 `Plan.md/research.md`(12차)와 이번 실측이다.

---

## 0. 한눈에 보는 결론

| 항목 | 결론 |
|---|---|
| **담당자 수** | **상시 8명 = 구현 7 + 검증 1.** Blender MCP를 다시 쓰면 +1(3D 담당) → 9명 |
| 구현 담당 7 | `net-specialist` · `escape-core` · `escape-items` · `monster-specialist` · `player-specialist` · `ui-audio-specialist` · `map-specialist` |
| 검증 담당 1 | `unity-verifier`(코드 수정 권한 없음, 한 번에 하나) |
| 더 늘리지 않는 이유 | 탈출 모드를 더 쪼개도 `EscapeAuthority`(2,360줄) 한 파일에 계속 모인다 — 지금 늘리면 담당자 수만큼 충돌이 는다. **구조를 먼저 고친 뒤**(1~2단계) 다시 잰다 |
| 더 줄이지 않는 이유 | 영역마다 쓰는 지식이 다르다(Photon/Steam 전송 · 방장 판정 · 투척 물리 · 맵 빌더·NavMesh · UI 스킨·소리). 합치면 한 담당자가 1만 5천~2만 줄 넘게 맡는다 |
| **꼭 해야 할 구조 정리** | ① `EscapeAuthority`를 **요청별 처리기**로 쪼개기 ② 도구 동작을 **도구별 전략 객체**로 ③ `EscapeState`를 **읽기 전용 보기 + 쓰기 창구**로 ④ Photon 전용 게임 코드를 **NET_PHOTON 어셈블리**로 ⑤ 캐릭터 계약 넓히기 ⑥ 경계 지킴 검사 |
| 기대 효과 | 탈출 모드 아이템 요청 19종과 도구 15종을 `escape-items`가 **`escape-core` 파일을 건드리지 않고** 더하고 고친다. 동시에 일할 수 있는 담당자 쌍이 늘고, 리뷰 범위가 좁아진다 |

---

## 1. 조사 방법

1. **배정 도구로 전체 측정**: `python3 tools/owners.py --report` — 런타임·에디터 C# 전부(주인 없는 파일 0개).
2. **결합도**: 파일마다 선언된 형식(클래스·구조체·인터페이스·열거형)을 담당자에 매기고, 각 파일이 부르는 형식 이름을 세어 "자기 영역 참조 / 다른 영역 참조"를 냈다(주석·문자열 제외).
3. **변경 기록**: 최근 C# 변경 커밋 38개에서 커밋마다 건드린 담당자 수와 함께 바뀐 쌍을 셌다(저장소 기록이 63개라 표본이 작다 — 7장 위험).
4. **경계를 깨는 지점 정독**: `EscapeAuthority`(147개 멤버를 기능별로 분류), `EscapeNet`(`EscapeOp` 31종·`EscapeRequest`), `EscapeState`(목록 16개), `Data/ToolSO`(`ToolKind` 15종), `ToolHitReceiver`·`ToolUser`의 종류 분기, `EscapeManager` 정적 창구 사용처, 이미 있는 경계 인터페이스(`IChestRoom`·`ILootReach`·`IDropContext`·`IDropSite`), `Net/` 감싸는 층, `IGameCharacter`.

---

## 2. 코드베이스 실측

### 2.1 담당자별 양(`tools/owners.py --report`)

| 담당자 | 파일 | 줄 | 비율 | 메모 |
|---|---:|---:|---:|---|
| `map-specialist` | 97 | 21,438 | 21.5% | 그중 `Editor/Maps` 16,359줄 — 맵 빌더라 바뀌는 횟수는 적다 |
| `escape-core` | 78 | 15,001 | 15.0% | `EscapeAuthority` 2,360줄이 여기 |
| (시험 `tests`) | 72 | 14,202 | 14.2% | 시험 대상 코드의 담당자가 맡는다 |
| `ui-audio-specialist` | 88 | 11,051 | 11.1% | |
| `escape-items` | 80 | 10,931 | 10.9% | 판정 코드 약 970줄은 아직 `EscapeAuthority` 안(2.4) |
| `net-specialist` | 95 | 10,540 | 10.5% | |
| `monster-specialist` | 76 | 9,461 | 9.5% | |
| `player-specialist` | 73 | 7,294 | 7.3% | |

### 2.2 결합도(자기 영역 참조 비율)

| 담당자 | 자기 / 다른 | 자기 비율 | 해석 |
|---|---|---:|---|
| `net-specialist` | 622 / 96 | **86.6%** | 기반 계층. 남을 거의 안 부르고 모두가 부른다 — 이상적 |
| `ui-audio-specialist` | 394 / 183 | 68.3% | 다른 영역 참조 대부분이 `net`(기반) |
| `map-specialist` | 399 / 222 | 64.3% | |
| `player-specialist` | 234 / 166 | 58.5% | |
| `escape-core` | 431 / 344 | 55.6% | → `escape-items` 102회(판정 안에 아이템 코드가 있음) |
| `monster-specialist` | 296 / 349 | 45.9% | 다른 영역 참조의 절반이 `net` |
| `escape-items` | 281 / 511 | **35.5%** | → `escape-core` 179회 — 판정·상태를 `EscapeAuthority`·`EscapeState`에 기댄다 |

`escape-items → escape-core`(179)와 `escape-core → escape-items`(102)가 **양방향**이라는 점이 핵심이다. 아이템이 판 흐름을 부르는 것(아래 → 위)은 자연스럽지만, 판 흐름이 아이템을 부르는 것(위 → 아래)은 판정 코드가 한 클래스에 섞여 있어서 생긴다.

### 2.3 변경 기록(최근 C# 커밋 38개)

- 커밋 하나가 건드린 담당자 수: 1명 8 · 2명 7 · 3명 4 · 4명 4 · 5명 4 · 6명 3 · 7명 4 · 8명 4.
- 함께 바뀐 쌍 상위: `escape-core`+`monster`(18), `escape-core`+`map`(17), `escape-core`+`escape-items`(16).
- 이 저장소는 요청 여러 개를 큰 커밋 하나로 올리는 일이 많아 숫자가 부풀려진다. 그래도 **`escape-core`가 거의 모든 쌍에 끼는 것**은 분명하다 — 판정이 한 파일에 모여 있기 때문이다.

### 2.4 경계를 깨는 지점(정독 결과)

| # | 지점 | 실측 | 경계에 주는 영향 |
|---|---|---|---|
| B1 | `Escape/EscapeAuthority.cs` | 2,360줄 · 멤버 147개 · 요청 `switch (r.Op)` 31종(`:757~795`) · 도구 `switch (def.Tool.Kind)`(`:1799`) · 사람별 표(`Dictionary<int, …>`) 약 20개. 아이템 기능 코드 약 970줄(41%: `ToolUse` 60·`Throw` 66·`BazookaExplode` 45·`DecoyCatch` 38·`CarriageBoard` 31·`TryCannonLanding` 27 …), 판 흐름 약 1,370줄 | 아이템 하나를 고쳐도 `escape-core` 파일을 고친다 → 두 담당자가 같은 파일에서 부딪힌다 |
| B2 | `ToolKind` 분기 | `ToolUser` 25곳 · `ToolHitReceiver` 24곳(`Apply` 안 `switch` 2개) · `EscapeAuthority` 13 · `ProjectileSystem` 10 · `ToolSO` 7(`IsThrown`·`HitsArea`가 종류 비교) · 그 밖 11개 파일 — 합계 약 100곳 | 도구 하나를 더하면 4~5개 파일을 고친다(개방·폐쇄 원칙 위반). 그중 하나가 `escape-core` 파일 |
| B3 | `EscapeState` 공개 가변 | 목록 16개(`Items`·`Chests`·`Buildings`·`Bombs`·`Decoys`·`Carriages`·`Cannons`·`Puddles`·`Slows`·`Glides`·`Warps` …)가 `public readonly List<T>`, 구조체 필드도 모두 `public`. **실제 쓰기는 `EscapeAuthority` 한 곳(64군데)뿐** | 규율은 지켜지고 있지만 컴파일러가 막지 않는다. 처리기를 여러 파일로 나누면 "누가 어느 목록을 쓰나"가 흩어진다 |
| B4 | `EscapeManager` 정적 창구 | 43개 파일이 `EscapeManager.Instance`(36)·`ActionsAllowed`(20)·`HasLeftMap`(19)·`IsActive`(11)·`IsRidingVehicle`(6) 등을 직접 부른다 | 모든 담당자가 탈출 모드 조립자에 묶인다. 시험에서 바꿔 끼우기 어렵다 |
| B5 | Photon 직접 참조 | 게임 어셈블리 `TagOfChaos.Scripts`가 PUN·Photon Voice를 참조(12차 X-01). Photon 전용 게임 코드 8~9개 파일 | `net-specialist`가 아닌 영역(`Lobby/` 화면 등)에서도 Photon 타입을 만질 수 있다 |
| B6 | 캐릭터 계약 우회 | `IGameCharacter`가 있는데 `is HideOrSeekPlayer` 다운캐스트(`ToolUser.cs:374,388`, `EscapeAuthority.cs:312,322,324`) | 아이템·판정 코드가 `player-specialist`의 구체 클래스에 묶인다 |

이미 잘된 경계도 있다 — 그대로 살린다.
- `Net/`: 역할별 인터페이스(`INetSession`·`INetClock`·`INetMessenger`·`INetState`)와 템플릿 메서드 부모(`NetBackendBase`), 형식 있는 메시지 처리기(`MessageHandler<T>`).
- 탈출 모드 안의 작은 경계 인터페이스: `IChestRoom`(`Loot/IdleItemReturner.cs:15`), `ILootReach`(`Loot/ChestLoot.cs:24`), `IDropContext`·`IDropSite`(`ItemDropper.cs:15`). **방장 규칙을 좁은 인터페이스로 빌려주는 방식이 이미 쓰이고 있다** — 3장 설계는 이 방식을 넓히는 것이다.
- `IMonsterModifier`(괴물 강화 목록), `IInteractable`(상호작용), `ToolSO`의 캡슐화(필드 `private`, 읽기 속성만).

---

## 3. 담당자 수 결정

### 3.1 기준

| 기준 | 내용 | 측정 |
|---|---|---|
| C1 크기 | 한 담당자가 맡은 코드를 한 번에 이해할 수 있는가 | 자주 바뀌는 코드 기준 약 1만~1만 5천 줄 이하 |
| C2 응집 | 맡은 코드끼리 서로 부르는가 | 자기 영역 참조 비율(2.2) |
| C3 요청 대응 | 사용자 요청 하나를 담당자 1~2명이 끝내는가 | 변경 기록(2.3), 요청 단위(물풍선·마차·맵·소리) |
| C4 동시 작업 | 두 담당자가 같은 파일을 동시에 고칠 일이 적은가 | 공유 "뜨거운 파일" 수(B1~B4) |
| C5 전문성 | 리뷰에 필요한 지식이 다른가 | 네트워크·판정·물리·맵 도구·UI/소리 |

### 3.2 후보 비교

| 안 | 구성 | C1 | C2·C3 | C4 | C5 | 판단 |
|---|---|---|---|---|---|---|
| A. 5명 | net · escape(전부) · monster · player+ui · map | ❌ escape 2.6만 줄 | △ | ✅ | ❌ UI·조작 섞임 | 큰 담당자가 병목 |
| **B. 8명(현재)** | net · escape-core · escape-items · monster · player · ui-audio · map + verifier | ✅ 모두 1.5만 줄 이하(맵 빌더 제외) | ✅ 요청 대부분 1~2명 | ⚠️ `EscapeAuthority` 공유 → **1~2단계로 해소** | ✅ | **채택** |
| C. 11명 | B + escape-items를 도구/탈것/AI로 3분할 + giant 분리 | ✅ | ❌ 도구·탈것·AI가 같은 판정·같은 `ToolUser`를 공유 | ❌ 공유 파일이 담당자 수만큼 늘어남 | △ | 구조 정리 전에는 손해 |

### 3.3 결론

- **지금은 8명(B안).** 구현 7 + 검증 1. 정확한 파일 배정은 `.claude/agents/OWNERS`.
- **조건부 +1**: Blender MCP를 다시 켜면 `blender-artist`(3D 모델·리깅·애니메이션, `ArtSource/`·`transfer/`·FBX) 추가 → 9명.
- **다시 잴 때**: 1~2단계가 끝나면 2.2·2.3을 다시 재서, `escape-items` 자기 참조 비율이 50%를 넘고 `escape-core ↔ escape-items` 함께 바뀜이 절반 아래로 내려가면 B안 유지가 맞다는 뜻이다. 아이템 처리기가 많아져 `escape-items`가 1만 5천 줄을 넘으면 그때 C안(도구/탈것·AI 분리)을 검토한다.

---

## 4. 경계를 코드로 지키는 객체지향 설계

### 4.0 4특성을 어떻게 쓰나

| 특성 | 이 계획에서 하는 일 |
|---|---|
| 추상화 | 담당자 경계마다 **좁은 인터페이스**를 둔다: `IEscapeRequestHandler`(요청 하나), `IEscapeHost`(처리기가 빌려 쓰는 방장 기능), `IToolBehavior`(도구 하나), `IEscapeStateView`(읽기 전용 상태), `IEscapeSession`(탈출 모드 조회) |
| 캡슐화 | 사람별 표(쿨타임·연타 간격)를 **그 처리기 안에** 숨긴다. 상태 쓰기는 `EscapeStateWriter` 한 창구로만. 처리기는 `EscapeAuthority`의 `private` 도우미 전체가 아니라 `IEscapeHost`에 연 것만 본다 |
| 상속 | **템플릿 메서드 부모**로 공통 흐름을 고정한다: `EscapeRequestHandler`(자격 → 검증 → 적용), `ToolBehavior`(기본 동작). 상속은 1단만, 나머지는 `sealed` |
| 다형성 | `switch (r.Op)`·`switch (Tool.Kind)`를 **등록 표(사전) + 가상 호출**로 바꾼다. 담당자는 자기 처리기·전략 클래스만 더한다 |

### 4.1 [1단계] 요청별 처리기 — `EscapeAuthority` 쪼개기 (B1)

**목표**: `EscapeAuthority`는 "요청을 받아 맞는 처리기에 넘기고 바뀌면 `Commit`"하는 얇은 라우터 + 판 흐름 공용 기능만 남는다. 요청 31종을 담당자별 파일로 나눈다.

| 담당 | 처리기(현재 `EscapeAuthority` 메서드) |
|---|---|
| `escape-core` (12종) | `OpenChest` · `RocketInsert` · `RocketBoard` · `Exit` · `RepairBegin` · `RepairStop` · `RepairFinish` · `DismantleBegin` · `Dismantle` · `RainbowOpen` · `RainbowBreak` · `RainbowHit` |
| `escape-items` (19종) | `PickUp` · `Drop` · `DropAll` · `ToolUse` · `Throw` · `HatFly` · `HatEscape` · `PlaceBomb` · `RemoveBomb` · `CageMash` · `DecoyCatch` · `CarriageBoard` · `CannonBoard` · `SkyCannonBoard` · `MonsterWarp` · `GlideOpen` · `GlideClose` · `FellFromSky` · `SearchBomb`(옛 요청 — 받지 않음) |

**새 파일과 주인**

| 파일 | 주인 | 내용 |
|---|---|---|
| `Escape/Requests/IEscapeRequestHandler.cs` | `escape-core` | 계약 + 템플릿 부모 + `IPlayerScoped` |
| `Escape/Requests/IEscapeHost.cs` | `escape-core` | 처리기가 빌려 쓰는 방장 기능 |
| `Escape/Requests/Core/*.cs` + `EscapeCoreHandlers.cs`(설치) | `escape-core` | 판 흐름 처리기 12개 |
| `Escape/Requests/Items/*.cs` + `EscapeItemHandlers.cs`(설치) | `escape-items` | 아이템 처리기 19개 |

**계약과 템플릿 부모**(추상화·상속)

```csharp
using UnityEngine;

// 요청 한 종류를 맡는 처리기(방장에서만 돈다). EscapeAuthority는 Op로 고르기만 한다.
public interface IEscapeRequestHandler
{
    EscapeOp Op { get; }
    bool NeedsTrustedPosition { get; }      // 방금 불가능한 이동을 한 사람의 요청을 막을지(지금 NeedsTrustedPosition 표)
    bool Handle(in EscapeRequest request);  // true = 상태가 바뀌었다(라우터가 Commit)
}

// 사람별 값(쿨타임·연타 간격 등)을 가진 처리기. 나간 사람만 비운다(OnPlayerLeft, 10.1 0b).
public interface IPlayerScoped
{
    void Forget(int actor);
    void ForgetAll();
}

// 공통 흐름은 부모가 고정한다: 자격 확인 → 검증 → 적용. 하위는 검증·적용만 쓴다(템플릿 메서드).
public abstract class EscapeRequestHandler : IEscapeRequestHandler
{
    protected EscapeRequestHandler(IEscapeHost host) { Host = host; }

    protected IEscapeHost Host { get; }
    protected EscapeStateWriter State => Host.Writer;

    public abstract EscapeOp Op { get; }
    public virtual bool NeedsTrustedPosition => true;
    protected virtual bool RequiresActiveEscaper => false; // 10.1 0a: 예전에 앞에서 IsActiveEscaper를 보던 처리기만 true로 재정의

    public bool Handle(in EscapeRequest r)
    {
        if (RequiresActiveEscaper && !Host.IsActiveEscaper(r.Sender)) return false;
        return Validate(r) && Apply(r);
    }

    protected virtual bool Validate(in EscapeRequest r) => true;
    protected abstract bool Apply(in EscapeRequest r);
}
```

**처리기가 빌려 쓰는 방장 기능**(캡슐화) — 지금 `EscapeAuthority`의 `private` 도우미 가운데 처리기에 필요한 것만 연다. `IDropContext`·`IChestRoom`과 같은 방식이다.

```csharp
using UnityEngine;

public interface IEscapeHost
{
    IEscapeStateView View { get; }          // 읽기(4.3)
    EscapeStateWriter Writer { get; }       // 쓰기(4.3) — 처리기 밖으로 내보내지 않는다
    EscapeCatalogSO Catalog { get; }
    IEscapeWorld World { get; }             // 씬 정보: BuildingTransform·ChestPosition·SafeGroundPoint(EscapeManager가 구현)

    bool IsActiveEscaper(int actor);                        // 지금 EscapeAuthority.IsActiveEscaper(:2173)
    bool IsNear(int actor, Vector3 target, float reach);    // :2280
    bool TryLastPosition(int actor, out Vector3 at);        // 방장이 받은 마지막 위치
    int HeldTool(int actor, ToolKind kind);                 // :2069
    void UseUpTool(int item);                               // :2081
    void Give(int actor, int item, Vector3 fallbackGround); // :2181
    void NoticeTo(int actor, EscapeNoticeKind kind, string text); // :2306
}
```

**아이템 처리기 예** — 지금 `EscapeAuthority.CageMash`(`:1481`)와 `mashAt` 표를 그대로 옮긴 모양이다. 연타 간격 표가 처리기 안에 숨는다.

```csharp
using System.Collections.Generic;
using UnityEngine;

// 사이렌 철창 안에서 점프 연타(§68 GP5). 주인: escape-items
public sealed class CageMashHandler : EscapeRequestHandler, IPlayerScoped
{
    private readonly Dictionary<int, float> mashAt = new Dictionary<int, float>();

    public CageMashHandler(IEscapeHost host) : base(host) { }

    public override EscapeOp Op => EscapeOp.CageMash;

    protected override bool Validate(in EscapeRequest r) =>
        !RoomState.IsMonster(r.Sender) && Host.View.BombIndex(r.A) >= 0;

    protected override bool Apply(in EscapeRequest r)
    {
        int i = Host.View.BombIndex(r.A);
        EscapeState.Bomb bomb = Host.View.Bombs[i];
        if (!bomb.Caged || !Host.TryLastPosition(r.Sender, out Vector3 at)) return false;
        if (!SirenCage.Ring(Host.World.BuildingTransform(bomb.Building), out Vector3 c, out float radius)
            || !SirenCage.Inside(at, c, radius + 1f)) return false;
        if (mashAt.TryGetValue(r.Sender, out float last) && Time.time - last < SirenCage.MashMinInterval) return false;
        mashAt[r.Sender] = Time.time;

        bomb.Mash++;
        bool broken = SirenCage.ShouldRelease(bomb.Mash, bomb.CagedAt, Net.Clock.Time);
        if (broken) { bomb.Spent = true; bomb.SpentAt = Net.Clock.Time; }
        State.SetBomb(i, bomb);
        return broken || bomb.Mash % 3 == 0; // 게이지는 3번마다 보낸다(지금과 같음)
    }

    public void Forget(int actor) => mashAt.Remove(actor);
    public void ForgetAll() => mashAt.Clear();
}
```

**라우터**(다형성) — `EscapeAuthority.Handle`(`:747`)의 33줄 `switch`가 사전 조회 한 번이 된다. 의심 이동 검사·`ActionsAllowed`는 지금처럼 라우터가 한다.

```csharp
using System.Collections.Generic;

// 지금 선언은 `public sealed class EscapeAuthority : IChestRoom`(:12) — partial로 나눠 라우터 부분을 따로 둔다
public sealed partial class EscapeAuthority : IChestRoom, IEscapeHost
{
    private readonly Dictionary<EscapeOp, IEscapeRequestHandler> handlers = new Dictionary<EscapeOp, IEscapeRequestHandler>();
    private readonly List<IPlayerScoped> playerScoped = new List<IPlayerScoped>();

    public void Register(IEscapeRequestHandler handler)
    {
        if (handlers.ContainsKey(handler.Op))
            throw new System.InvalidOperationException("[EscapeAuthority] Duplicate handler for " + handler.Op);
        handlers.Add(handler.Op, handler);
        if (handler is IPlayerScoped scoped) playerScoped.Add(scoped);
    }

    public void Handle(EscapeRequest r)
    {
        if (State == null || !EscapeManager.ActionsAllowed) return;
        if (!handlers.TryGetValue(r.Op, out IEscapeRequestHandler h)) return;
        if (IsSuspect(r.Sender) && h.NeedsTrustedPosition) return;
        if (h.Handle(r)) Commit();
    }

    // 나간 사람: 처리기마다 자기 표를 비운다(OnPlayerLeft에서만, 10.1 0b — 잡힘·방장 교체 때는 그대로)
    private void ForgetPlayer(int actor) { for (int i = 0; i < playerScoped.Count; i++) playerScoped[i].Forget(actor); }
}
```

**설치는 담당자별 파일 하나씩** — 새 요청을 더할 때 상대 담당자 파일을 고치지 않는다.

```csharp
// 주인: escape-items. 아이템 요청을 더하면 여기 한 줄을 더한다.
public static class EscapeItemHandlers
{
    public static void Install(EscapeAuthority authority, IEscapeHost host)
    {
        authority.Register(new CageMashHandler(host));
        authority.Register(new GlideOpenHandler(host));
        authority.Register(new ThrowHandler(host));
        authority.Register(new ToolUseHandler(host, ToolBehaviors.Default));
        // ...19종
    }
}
```

- **네트워크 형식은 바뀌지 않는다.** `EscapeOp` 번호·`EscapeRequest` 페이로드·`EscapeState` 직렬화(`FormatVersion` 15) 그대로다 → 옛 빌드와 섞여도 같다.
- **늦게 들어온 사람**: 처리기는 상태를 갖지 않는다(상태는 `EscapeState`) → 지금과 같이 공유 상태 스냅숏으로 받는다.
- **방장 교체·나간 사람**(10.1 0b 결정, 리뷰로 정정): 원본은 사람별 표를 비우지 않았으므로 1단계에서는 나간 사람·잡힘(`OnPlayerBroken`)·방장 교체(`Adopt`) 어느 때도 비우지 않는다(`ForgetPlayer`는 부르지 않는 자리) — 지금 동작 그대로다. 새 방장은 자기 화면에서 따로 쌓아 둔 표(예: `NoteApprovedUse`가 적은 쿨타임)를 그대로 쓰고, 쿨타임은 지금처럼 보낸 사람 시각 `Stamp` 기준 판정을 유지한다.

### 4.2 [2단계] 도구 동작을 도구별 전략으로 (B2)

**목표**: 16개 파일에 흩어진 `ToolKind` 분기 약 100곳을 도구별 클래스 하나로 모은다. 도구 하나 = 데이터(`ToolSO`, 이미 캡슐화됨) + 동작(`IToolBehavior`). 주인: `escape-items`.

```csharp
using UnityEngine;

// 한 번 쓴 도구가 맞힌 결과(지금 ToolHitReceiver.Apply의 인자 묶음 :90)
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
        Item = item; Targets = targets; Point = point; Color = color; HitAt = hitAt; Knock = knock;
    }
}

// 도구 한 종류의 동작. 수치는 ToolSO, 동작은 여기.
public interface IToolBehavior
{
    ToolKind Kind { get; }
    bool IsThrown { get; }   // 지금 ToolSO.IsThrown(:50)의 종류 비교를 대신한다
    bool HitsArea { get; }   // ToolSO.HitsArea(:51)

    // 방장: 쓰기 요청을 받아 맞은 대상을 정한다(지금 EscapeAuthority.ToolUse의 switch :1799)
    bool TryUse(IEscapeHost host, in EscapeRequest request, ToolSO tool, out int[] targets);

    // 모든 화면: 효과·소리·맞은 사람 반응(지금 ToolHitReceiver.Apply의 switch 2개 :92, :128)
    void PlayHit(in ToolHit hit);
}

// 대부분의 도구가 같은 기본 동작을 쓴다(상속 1단). 다른 도구만 필요한 것을 재정의한다.
public abstract class ToolBehavior : IToolBehavior
{
    public abstract ToolKind Kind { get; }
    public virtual bool IsThrown => false;
    public virtual bool HitsArea => false;

    public virtual bool TryUse(IEscapeHost host, in EscapeRequest r, ToolSO tool, out int[] targets)
    {
        targets = ToolTargets.Valid(host, r.Sender, tool, r.Pos, r.Targets); // 지금 ValidTargets(:1984)
        return true;
    }

    public virtual void PlayHit(in ToolHit hit) => ToolFx.Play(Kind, hit.Point, hit.Item.Tint);
}

public sealed class StunGunBehavior : ToolBehavior
{
    public override ToolKind Kind => ToolKind.StunGun;

    public override void PlayHit(in ToolHit hit)
    {
        if (hit.Targets.Length > 0) GameAudio.PlayAt(SoundId.StunHit, hit.Point);
        ToolHitTargets.Shock(hit, knockdownCookies: true); // 쿠키·스파이 쓰러짐, 술래는 전기만(§99.8)
    }
}

public sealed class WaterBalloonBehavior : ToolBehavior
{
    public override ToolKind Kind => ToolKind.WaterBalloon;
    public override bool IsThrown => true;
    public override bool HitsArea => true;
    public override bool TryUse(IEscapeHost host, in EscapeRequest r, ToolSO tool, out int[] targets)
    {
        targets = null;
        return false; // 던지는 도구는 Throw 요청으로만(지금 :1797과 같음)
    }
}
```

```csharp
using System.Collections.Generic;

// 종류 → 동작 표(다형성). 새 도구 = 클래스 하나 + 여기 한 줄.
public sealed class ToolBehaviors
{
    public static readonly ToolBehaviors Default = new ToolBehaviors(
        new HammerBehavior(), new StunGunBehavior(), new WaterBalloonBehavior(), new SkatesBehavior(),
        new PumpkinBehavior(), new RecorderBehavior(), new FlashbangBehavior(), new SearchBombBehavior(),
        new ColaCannonBehavior(), new BazookaBehavior(), new GumTrapBehavior(), new NoiseBombBehavior(),
        new HeliHatBehavior(), new DismantleBehavior(), new ParagliderBehavior());

    private readonly Dictionary<ToolKind, IToolBehavior> byKind = new Dictionary<ToolKind, IToolBehavior>();

    public ToolBehaviors(params IToolBehavior[] behaviors)
    {
        foreach (IToolBehavior b in behaviors) byKind.Add(b.Kind, b);
    }

    public IToolBehavior For(ToolKind kind) => byKind[kind];
}
```

- `ToolSO.IsThrown`·`HitsArea`는 `ToolBehaviors.Default.For(kind).IsThrown`으로 바꾼다(에셋 값은 그대로).
- 시험: "모든 `ToolKind` 값에 동작이 하나씩 있다"를 EditMode 시험으로 지킨다(새 도구를 더하고 동작을 빠뜨리면 실패).

### 4.3 [3단계] 상태 읽기 전용 보기 + 쓰기 창구 (B3)

**목표**: 화면(Presenter·View)은 **읽기 전용 보기**만, 처리기는 **쓰기 창구**로만 상태를 바꾼다. 직렬화 형식은 그대로다.

```csharp
using System.Collections.Generic;

// 화면 코드가 받는 것(추상화). 목록은 IReadOnlyList라 Add·Remove·칸 덮어쓰기가 컴파일되지 않는다.
public interface IEscapeStateView
{
    IReadOnlyList<EscapeState.Item> Items { get; }
    IReadOnlyList<EscapeState.Chest> Chests { get; }
    IReadOnlyList<EscapeState.Building> Buildings { get; }
    IReadOnlyList<EscapeState.Bomb> Bombs { get; }
    IReadOnlyList<EscapeState.Decoy> Decoys { get; }
    IReadOnlyList<EscapeState.Carriage> Carriages { get; }
    IReadOnlyList<EscapeState.Cannon> Cannons { get; }
    // ...나머지 목록과 지금의 조회 메서드(HeldItemAt :312, BombIndex :372, GlideIndex :248, FlightIndex :333)
    int HeldItemAt(int actor, int slot);
    int BombIndex(int id);
}

// 쓰기는 이 창구 하나(캡슐화). 방장 처리기만 IEscapeHost.Writer로 받는다.
public sealed class EscapeStateWriter
{
    private readonly EscapeState state;

    internal EscapeStateWriter(EscapeState state) { this.state = state; }

    public void SetBomb(int index, EscapeState.Bomb bomb) => state.MutableBombs[index] = bomb;
    public void AddGlide(int actor, double at) => state.MutableGlides.Add(new EscapeState.Glide { Actor = actor, At = at });
    public void RemoveGlide(int index) => state.MutableGlides.RemoveAt(index);
    // ...목록마다 필요한 쓰기만
}
```

- `EscapeState`는 `IEscapeStateView`를 구현하고, 목록 필드를 `internal`(`MutableBombs` 등)로 숨긴다. `EscapeState`·`EscapeStateWriter`는 같은 어셈블리라 `internal`로 충분하다.
- 옮기는 순서: ① `IEscapeStateView`를 더하고 화면 코드를 보기로 바꿈(동작 변화 없음) → ② 처리기가 `Writer`를 쓰게 함(1단계와 함께) → ③ 마지막에 목록을 `internal`로 닫음(컴파일러가 남은 직접 쓰기를 다 찾아 준다).

### 4.4 [4단계] `EscapeManager` 정적 창구 줄이기 (B4)

**목표**: 43개 파일이 부르는 `EscapeManager.Instance`·`ActionsAllowed`·`HasLeftMap` 등을 **인터페이스 하나**로 받아, 담당자들이 탈출 모드 조립자(구체 클래스)에 묶이지 않게 한다. 정적 속성은 당분간 어댑터로 남겨 한 번에 바꾸지 않는다.

```csharp
// 탈출 모드에서 다른 영역이 묻는 것(추상화). 구현은 EscapeManager.
public interface IEscapeSession
{
    bool IsActive { get; }
    bool ActionsAllowed { get; }
    bool HasLeftMap(int actor);
    bool HasEscaped(int actor);
    bool IsRidingVehicle(int actor);
    IEscapeStateView State { get; }
}

public static class EscapeSessions
{
    // 판이 없으면 아무것도 허락하지 않는 빈 세션(Null Object) — null 검사가 사라진다
    private static readonly IEscapeSession none = new NoEscapeSession();
    private static IEscapeSession current;

    public static IEscapeSession Current => current ?? none;

    internal static void Bind(IEscapeSession session) => current = session;   // EscapeManager.Awake
    internal static void Unbind(IEscapeSession session) { if (current == session) current = null; }   // EscapeManager.OnDestroy

    private sealed class NoEscapeSession : IEscapeSession
    {
        public bool IsActive => false;
        public bool ActionsAllowed => false;
        public bool HasLeftMap(int actor) => false;
        public bool HasEscaped(int actor) => false;
        public bool IsRidingVehicle(int actor) => false;
        public IEscapeStateView State => null;
    }
}
```

- `monster`·`player`·`map`·`ui-audio` 쪽 파일부터 `EscapeSessions.Current`로 바꾼다. 탈출 모드 내부는 마지막에.

### 4.5 [5단계] Photon 전용 게임 코드 분리 (B5, 12차 X-01) — `net-specialist`

**목표**: 게임 어셈블리에서 PUN 참조를 지운다. 개발 빌드에서는 지금처럼 Photon으로 시험한다(한 PC 여러 창).

| 새 어셈블리 | 조건 | 옮길 파일 |
|---|---|---|
| `TagOfChaos.Photon`(`Assets/02. Scripts/PhotonOnly/`) | `defineConstraints: NET_PHOTON`, 참조: `TagOfChaos.Scripts`·`TagOfChaos.Net`·PUN·Photon Voice | `RegionSelector`·`RegionMove`·`RoomPropertyGuard`·`PhotonVoiceService`·`OfflineModeBootstrap`·`StallWatch`·`NetJumpProbe`, `LobbyController`의 Photon 접속 부분 |

```csharp
// 게임 어셈블리에 남는 계약(추상화). Photon 어셈블리가 구현하고 스스로 등록한다(지금 NetBackendRegistry와 같은 방식).
public interface IRegionService
{
    bool Available { get; }                 // Photon이 아니면 false — 로비가 지역 칸을 숨긴다
    string Current { get; }
    System.Collections.Generic.IReadOnlyList<string> Regions { get; }
    void MoveTo(string region);
}

public static class RegionServices
{
    private static IRegionService current = new NoRegions();
    public static IRegionService Current => current;
    public static void Register(IRegionService service) => current = service ?? new NoRegions();

    private sealed class NoRegions : IRegionService
    {
        public bool Available => false;
        public string Current => null;
        public System.Collections.Generic.IReadOnlyList<string> Regions => System.Array.Empty<string>();
        public void MoveTo(string region) { }
    }
}
```

- 로비 화면(`ui-audio-specialist`)은 `RegionServices.Current`만 보고, Photon 타입을 만질 수 없게 된다(컴파일러가 막음).
- `RoomPropertyGuard`의 `Net.Mode == NetModes.Photon`(12차 X-05)은 옮기면서 없어진다.
- 확인: 출시 정의(`NET_STEAM`만)로 플레이어 스크립트 컴파일 → `Managed/`에 `PhotonUnityNetworking.dll`이 없는지.

### 4.6 [6단계] 캐릭터 계약 넓히기 (B6) — `player-specialist` + `escape-items`

```csharp
// 판정 코드가 쿠키/괴물 구체 클래스로 내려가지 않게, 필요한 값만 계약에 올린다(추상화·다형성)
public interface IGameCharacter : ICameraFollowTarget
{
    CharacterRole Role { get; }
    NetEntity View { get; }
    UnityEngine.GameObject gameObject { get; }
    bool IsSpectatable { get; }
    bool CanInteract { get; }

    bool IsBroken { get; }                 // 새로: ToolUser.cs:374·388의 `is HideOrSeekPlayer other && other.IsBroken`
    bool IsDodgeInvulnerable { get; }      // 새로: 회피 무적(지금 HideOrSeekPlayer만)
}
```

- 괴물(`MonsterController`)은 `IsBroken => false`, `IsDodgeInvulnerable => false`를 구현한다.
- `EscapeAuthority.cs:312·322·324`의 다운캐스트는 1단계에서 처리기로 옮길 때 함께 계약 호출로 바꾼다.

### 4.7 [상시] 경계 지킴 장치 — 새 세션·GitHub에서도 자동

| 장치 | 내용 | 주인 |
|---|---|---|
| `pr_checks.py`에 `owners` 검사 | PR마다 `tools/owners.py --report`를 돌려 **주인 없는 C# 파일이 생기면 실패**(새 폴더를 만들면 `OWNERS`에 규칙을 더하게 함) | 메인 세션 |
| 공유 파일 경고 | `EscapeAuthority`·`EscapeState`·`EscapeNet`·`EscapeManager`가 `escape-core`가 아닌 작업에서 바뀌면 PR에 경고(3단계 뒤에는 처리기 파일이라 거의 없어짐) | 메인 세션 |
| EditMode 지킴 시험 | ① 모든 `EscapeOp`에 처리기가 정확히 하나 ② 모든 `ToolKind`에 동작이 하나 ③ 아이템 처리기는 `Escape/Requests/Items/`, 판 흐름 처리기는 `Escape/Requests/Core/`에만 | `escape-core`·`escape-items` |

`owners` 검사 모양(`tools/pr_checks.py`에 더함):

```python
def check_owners():
    """Every C# file under 02. Scripts and Editor has an owner in .claude/agents/OWNERS."""
    out = subprocess.run([sys.executable, "-I", os.path.join(ROOT, "tools", "owners.py"), "--report"],
                         cwd=ROOT, capture_output=True, text=True, encoding="utf-8")
    return [line[len("UNOWNED "):] + ": no owner in .claude/agents/OWNERS"
            for line in out.stdout.splitlines() if line.startswith("UNOWNED ")]
```

EditMode 지킴 시험 모양(`Assets/Editor/Tests/AgentBoundaryTests.cs`):

```csharp
using System;
using System.Linq;
using NUnit.Framework;

public class AgentBoundaryTests
{
    [Test]
    public void EveryEscapeOp_HasExactlyOneHandler()
    {
        var authority = EscapeAuthorityTestFactory.Create();   // 씬 없이 처리기만 설치
        foreach (EscapeOp op in Enum.GetValues(typeof(EscapeOp)))
            Assert.IsTrue(authority.HasHandler(op), op + " has no handler");
    }

    [Test]
    public void EveryToolKind_HasBehavior()
    {
        foreach (ToolKind kind in Enum.GetValues(typeof(ToolKind)))
            Assert.DoesNotThrow(() => ToolBehaviors.Default.For(kind), kind + " has no IToolBehavior");
    }

    [Test]
    public void ItemHandlers_LiveInItemsFolder()
    {
        Type[] itemOps = typeof(EscapeItemHandlers).Assembly.GetTypes()
            .Where(t => typeof(IEscapeRequestHandler).IsAssignableFrom(t) && !t.IsAbstract && t.Namespace == null)
            .ToArray();
        Assert.Greater(itemOps.Length, 0);
        // 실제 경로 대조는 AssetDatabase.FindAssets("t:MonoScript")로 스크립트 경로를 읽어 OWNERS와 맞춘다
    }
}
```

---

## 5. 단계별 작업

순서는 "뜨거운 파일(B1)을 먼저 식혀서 동시 작업을 늘린다"이다. 단계마다 `02_GitWorkflow.md` 흐름(구현 → 푸시 → PC 받아오기 + Unity 검증 → PR → 새 리뷰어 리뷰 → 메일)을 따른다.

| 단계 | 내용 | 구현 담당 | 리뷰 담당(새 인스턴스) | 동시 작업 | 완료 조건 |
|---|---|---|---|---|---|
| 0 ✅ | 담당자 8명 정의·`OWNERS`·`owners.py`·규칙(`03_Agents.md`)·`@claude review` | 메인 세션 | — | — | 끝남(`ac4eaf3b`) |
| 0.5 ✅ | 경계 지킴 장치(4.7) 앞부분 — `pr_checks.py`의 `owners` 검사(주인 없는 C# 파일 = 실패, 공유 탈출 파일 변경 = 경고). EditMode 지킴 시험 ①②③은 1·2단계에서 처리기·전략과 함께 넣는다 | 메인 세션 | — | — | 끝남(2026-12-01, 승인: 담당 8명·순서·지킴 장치 먼저) |
| 1a ✅ | 처리기 계약(`IEscapeRequestHandler`·`EscapeRequestHandler`·`IPlayerScoped`·`IEscapeHost`)과 라우터. 아직 처리기는 `switch`를 감싼 임시 처리기 1개 | `escape-core` | `escape-items`, `net` | 혼자 | 끝남(2026-12-01, `2c032173` — 처리기 표 라우터 + 임시 처리기, 1b 준비 `d2bffdaf`) |
| 1b ✅ | 판 흐름 처리기 12개 옮김 | `escape-core` | `escape-items` | 1c와 **동시**(각자 worktree) | 끝남(2026-12-01, `967b2e27` — `Escape/Requests/Core` 12종, 해당 임시 처리기 줄·메서드 삭제) |
| 1c ✅ | 아이템 처리기 19개 옮김(사람별 표 이동) | `escape-items` | `escape-core`, `monster`(바주카·순간이동·AI 잡기) | 1b와 동시 | 끝남(2026-12-01, `27ce8c60` — `Escape/Requests/Items` 19종, 사람별 표는 처리기 안 `IPlayerScoped`) |
| 1 정리 ✅ | (10.2 ③) `EscapeAuthority`의 임시 처리기 등록·옮겨 간 아이템 메서드·정적 도우미·사람별 표 삭제, `NoteApprovedUse`는 `ThrowHandler`로 넘김, 지킴 시험 ③ | `escape-core` | `escape-items` | 혼자 | 끝남(2026-12-01 — `EscapeAuthority` 2198 → 1570줄, `AgentBoundaryTests`에 처리기 폴더·임시 처리기 없음 시험. `LegacyRequestHandler.cs`는 `EscapeItemHandlerTests` 참조 한 줄을 `escape-items`가 지운 뒤 삭제). Play Mode ✅(쿠키·괴물 판, 콘솔 오류 0) |
| 2 ✅ | 도구 전략(`IToolBehavior` 15종) — `ToolUser`·`ToolHitReceiver`·`ProjectileSystem`·`ToolSO` 분기 제거 | `escape-items` | `escape-core`, `ui-audio`(소리·효과) | 3·5와 동시 가능 | `ToolKind` 분기 0곳(`ToolBehaviors` 밖) · 지킴 시험 ② · Play Mode 도구 12종 |
| 3 ✅ | `IEscapeStateView`·`EscapeStateWriter`, 목록 `internal` | `escape-core` | `escape-items` | 2와 동시(파일 겹침 없음 — 2는 Tool 파일, 3은 State·Presenter) | 직접 쓰기 0곳 · 화면 코드는 보기만 — 끝남(3c `a745f88e`·`d4b5681d`: 목록 16개 `internal` + `InternalsVisibleTo`는 Editor·EditorTests만, `IEscapeHost.State` 삭제, 지킴 시험 `GameCode_WritesEscapeStateListsOnlyThroughWriter`) |
| 4 ✅ | `IEscapeSession` — 다른 영역 43개 파일 | 영역별 담당(`monster`·`player`·`map`·`ui-audio`) **한 번에 한 영역씩** 또는 각자 worktree | `escape-core` | 담당자별 동시 | `EscapeManager.Instance` 외부 사용 0곳(어댑터만) — 끝남(`77e74cb6`: 15개 파일, 남은 4곳은 조립 자리·개발 도구, 지킴 시험 `OutsideEscape_UsesEscapeSessionNotManagerInstance`) |
| 5 ✅ | Photon 전용 어셈블리 | `net-specialist` | `ui-audio`(로비 화면) | 2·3과 동시 | 출시 정의 컴파일에 PUN 없음 · 개발 빌드 Photon 시험 그대로 |
| 6 ✅ | 캐릭터 계약 넓히기 | `player-specialist` 뒤 `escape-items` | `monster` | 순서대로 | 다운캐스트 0곳 — 끝남(`deabc54f`: `IsBroken`·`IsDodgeInvulnerable` 계약, 판정용 다운캐스트 6곳 제거. 쿠키 전용 값을 쓰는 다운캐스트 17곳은 범위 밖) |
| 7 ✅ | 다시 재기(2.1~2.3) | 메인 세션 | — | — | 3.3 기준으로 담당자 수 재판단 — 끝남(10.7: **8명 유지**) |

**네트워크 규칙 7번(늦게 들어온 사람·방장 교체)**: 1~4단계는 요청·상태·전송 형식을 바꾸지 않는다. 처리기의 사람별 표는 비우지 않으며(나간 사람·방장 교체 모두 지금과 같음, 10.1 0b 정정), 늦게 들어온 사람은 지금처럼 공유 상태 스냅숏으로 받는다. 5단계는 Photon 개발 빌드에서만 쓰는 코드라 Steam 경로에 영향이 없다.

---

## 6. 시험 계획

| 단계 | EditMode | Play Mode(사용자 PC Unity) | 멀티 |
|---|---|---|---|
| 1 | 전체 862개 + 지킴 시험 ①·③ | 맵 하나에서 요청 31종을 한 번씩(상자·수리·로켓·탈출·도구·던지기·마차·대포·함정·AI 잡기) | 두 창(Photon): 방장 나가기 → 새 방장이 요청을 계속 판정 |
| 2 | 지킴 시험 ② + `Request1115/1116`(들기·조준) | 도구 15종 사용·맞기·효과·소리 | — |
| 3 | 전체 | 판 한 판(화면이 상태와 같은지) | — |
| 4 | 전체 | 괴물·쿠키 한 판 | — |
| 5 | `NetLayerTests`(허용 목록 줄어듦) | 개발 빌드 Photon 로비·지역 이동 | 출시 정의 빌드 컴파일 |
| 6 | 전체 | 도구로 쓰러진 쿠키·괴물 판정 | — |

검증은 언제나 `tools/verify.py --sync-branch <브랜치> --expect-sha <커밋>`(PC 받아오기 + 컴파일 + Console + 시험)로 하고, 결과 표를 PR 본문에 붙인다.

---

## 7. 위험과 대응

| 위험 | 대응 |
|---|---|
| 1단계에서 요청 판정 순서·조건이 미묘하게 바뀜(의심 이동·`ActionsAllowed`·준비 시간) | 라우터가 지금 `Handle`의 앞부분을 그대로 유지. 처리기 하나씩 옮기며 그 요청의 기존 시험을 돌린다. 1a는 동작 변화 0을 먼저 확인 |
| 사람별 표를 처리기로 나누며 방장 교체·나간 사람 정리를 빠뜨림 | `IPlayerScoped`를 구현하지 않은 처리기가 `Dictionary<int, …>` 필드를 가지면 실패하는 지킴 시험 |
| 1b·1c 동시 작업 충돌 | 둘 다 `EscapeAuthority`에서 **자기 갈래만 지운다**. 메인 세션이 합칠 때 `switch` 블록만 충돌 — 1a에서 `switch`를 갈래별 한 줄 메서드 호출로 먼저 펴 두어 충돌 범위를 줄인다 |
| `EscapeState` 목록을 `internal`로 닫을 때 에디터 도구·시험이 깨짐 | 에디터·시험 어셈블리에 `InternalsVisibleTo`를 주거나 `EscapeStateWriter`를 쓰게 바꿈. 3단계 마지막에 한다 |
| 변경 기록 표본이 작음(63커밋) | 7단계에서 다시 잰다. 그때까지 늘어난 커밋으로 판단을 갱신 |
| Unity 검증은 PC 하나 — 동시 작업이 늘어도 검증은 줄 선다 | `unity-verifier`는 합친 뒤 한 번. 담당자 시험 모드는 자기 영역 시험만(수 초~수십 초) |
| 담당자 정의는 세션 시작 때만 읽힘 | 8장 — 정의를 바꾸면 새 세션에서 적용. 진행 중 세션은 일반 하위 에이전트에 정의 파일 내용을 넘겨 대체 |

---

## 8. 새 세션에 적용하는 방법

| 무엇 | 어디 | 새 세션에서 |
|---|---|---|
| 담당자 8명 정의 | `.claude/agents/*.md` | 세션 시작 때 자동으로 읽힌다(이름으로 부를 수 있음) |
| 파일 배정 | `.claude/agents/OWNERS` + `tools/owners.py` | 메인 세션·담당자·`@claude review`가 같은 표로 담당자를 고른다 |
| 배분·리뷰 규칙 | `.claude/rules/03_Agents.md`(이 문서를 가리킴) | 자동으로 읽힌다 |
| 작업 절차 | `.claude/rules/02_GitWorkflow.md` | 자동으로 읽힌다 |
| 이 계획 | `Plan.md/AgentPlan.md`, `Plan.md/README.md` 현재 문서 표 | 규칙이 가리키므로 구조 정리 작업 때 읽는다 |
| 한국어 리뷰 훅 | `.claude/settings.json`, `.claude/hooks/korean-review.mjs` | 자동 |

- **브랜치**: 새 세션이 시작하는 브랜치의 파일을 읽는다. `main`에도 같은 내용이 있어야 어느 브랜치에서 열어도 같다 → `feature/gameplay-overhaul`을 `main`에 병합한다(사용자).
- 정의를 바꾸면 그 세션 안에서는 바로 적용되지 않는다. 새 세션부터 적용된다.

---

## 9. 승인받을 것

1. 담당자 수: **상시 8명(구현 7 + 검증 1)**, Blender MCP를 다시 쓰면 9명 — 이대로 확정할까요?
2. 구조 정리 순서: **1단계(요청별 처리기) → 2(도구 전략)·3(상태 보기)·5(Photon 분리) 동시 → 4(정적 창구) → 6(캐릭터 계약) → 7(다시 재기)** — 이 순서로 진행할까요?
3. 4.7의 경계 지킴 장치(`pr_checks`의 `owners` 검사, 지킴 시험)를 1단계보다 먼저 넣을까요? 넣으면 이후 모든 PR에서 주인 없는 파일이 자동으로 걸립니다.

---

## 10. 1b~7단계 진행 결정(2026-12-01 사용자 인터뷰, 승인 대기)

> 1a 뒤 사용자 지시: "추천대로 진행 — 모든 작업과 단계가 완료될 때까지 멈추지 마라, 객체지향 4특성, 스위치(Photon ↔ Steam) 고려, 코드 변경 후 C# 컴파일 오류·Console Exception/Warning을 계속 확인, 구현 후 Play Mode에서 실제 동작 검증". 시작 전 질문 12개로 정한 것.

### 10.1 결정 사항
| # | 항목 | 결정 |
|---|---|---|
| 0a | 템플릿 부모 `RequiresActiveEscaper` 기본값(1a 리뷰 Medium) | **`false`** — 필요한 처리기만 켠다(PickUp·ToolUse·HatFly·HatEscape·CageMash·CarriageBoard·CannonBoard·SkyCannonBoard·GlideOpen 등 예전에 앞에서 검사하던 것) |
| 0b | 사람별 표 비우기(`IPlayerScoped`) 시점(1a 리뷰 Medium) | 원본은 아이템 사람별 표를 비우지 않았으므로 1단계에서는 비우지 않는다(리뷰로 정정, 2026-12-01). `ForgetPlayer`·`IPlayerScoped`는 자리만 남긴다. 4.1의 "새 방장은 빈 표" 서술도 틀렸다 |
| 1 | 범위 | 1b → 1c → 1 정리 → 2·3·5 → 4 → 6 → 7을 **끝까지 이어서**. 단계마다 컴파일·시험이 깨지면 그 단계에서 고친 뒤 다음으로 |
| 2 | PR | `feature/gameplay-overhaul`과 **PR #2에 계속** 쌓고, 단계마다 PR #2에 리뷰 하나. 병합은 마지막에 사용자가 한 번 |
| 3 | 리뷰 메일 | 단계마다 한 통(약 8통) |
| 4 | 원래 있던 버그 | **기록만**(보고·이 문서 10.5). 구조 정리와 섞지 않고 따로 계획·승인 뒤에 고친다 |
| 5 | PC Unity 에디터 | 진행 중 사용자는 에디터를 건드리지 않고, PC·터널·MCP를 켜 둔다 |
| 6 | 5단계 정의 기호 | ProjectSettings(`NET_PHOTON;NET_STEAM`) **그대로**. 출시 정의(`NET_STEAM`만) 컴파일은 잠깐 바꿔 확인하고 바로 되돌린다 |
| 7 | 4단계 범위 | **탈출 모드 밖** 파일(괴물·플레이어·맵·UI·네트워크)만 `IEscapeSession`으로. 탈출 모드 안쪽은 그대로 |
| 8 | 3단계 쓰기 잠금 | 목록을 `internal`로 닫고 **시험·에디터 어셈블리에만** `InternalsVisibleTo`. 게임 코드는 `EscapeStateWriter`로만 |
| 9 | 오프라인 판 여는 법 | Play 전에 CandyForest에 `OfflineModeBootstrap`을 **임시로 붙이고 저장하지 않음**(지금 어느 씬에도 없음). 끝나면 저장하지 않고 되돌림 — 씬·프리팹 변경 없음 |
| 10 | Play Mode 확인 내용 | 단계마다 바뀐 기능의 요청을 `EscapeManager.Instance.Request(op, …)`로 실제로 보내 상태 변화 + Console(예외·경고 0) 확인. **쿠키 판**(상자·줍기·떨어뜨리기·수리·로켓·도구·던지기·탈것·모자·패러글라이더)과 **괴물 판**(함정·AI 잡기·순간이동·무지개 상자 부수기) 두 판 |
| 11 | Photon ↔ Steam 확인 | Play는 **Photon 오프라인만**(Local은 혼자 판이 안 열리고 Steam은 PC 두 대 필요). Steam·Local 쪽은 새 코드에 Photon 타입 없음(PR 검사 photon + 리뷰)·감싸는 층 계약 EditMode 시험·출시 정의 컴파일로 갈음. Steam 두 PC 실기는 "시험 못 한 항목" |
| 12 | 단계가 안 돌아올 때 | 고치기 **3번** 뒤에도 컴파일 오류·새 시험 실패가 남으면 그 단계만 멈춘다(그 단계 변경을 되돌려 브랜치를 마지막 통과 상태로) → 원인을 보고하고 나머지 단계는 기다린다 |

### 10.2 진행 순서와 담당
| 순서 | 단계 | 구현 | 방식 | 리뷰(새 인스턴스) |
|---|---|---|---|---|
| ① | **1b 준비**: 0a·0b 반영, `IEscapeHost`·`IEscapeWorld`에 1a 리뷰 후보 목록(떨어뜨리기·이륙 자리·이동 검사 제외·도구 쿨타임 공용·AI 갇힘·상자 쌓임·마녀 타이머·난수·레시피·함정 쿨타임·`NoticeTo`·사람 찾기·추락 판정·하늘 대포 탑승, World의 맵 질의들) 추가, `NeedsTrusted(EscapeOp)` 읽기 창구 + 끝내는 요청 6종 고정 시험, 설치기 자리(`EscapeCoreHandlers`·`EscapeItemHandlers`를 먼저 설치하고 **등록 안 된 요청만** 임시 처리기로) | `escape-core` | 혼자 | `escape-items`, `net` |
| ② | **1b** 판 흐름 처리기 12종 / **1c** 아이템 처리기 19종(사람별 표를 처리기로 옮기고 `IPlayerScoped`) | `escape-core` / `escape-items` | **동시**, 각자 worktree. `escape-items`는 `EscapeAuthority`를 고치지 않는다 | 서로, + `monster`(1c: 바주카·순간이동·AI 잡기) |
| ③ ✅ | **1 정리**: `EscapeAuthority`에서 임시 처리기 줄과 옮겨 간 메서드 삭제, 지킴 시험 ③ | `escape-core` | 혼자 | `escape-items` |
| ④ | **2** 도구 전략 / **3** 상태 보기·쓰기 창구 / **5** Photon 전용 어셈블리 | `escape-items` / `escape-core`(+ 각 영역 처리기 변환은 주인이) / `net` | **동시**, 각자 worktree | `escape-core` / `escape-items` / `ui-audio` |
| ⑤ | **4** `IEscapeSession`(탈출 모드 밖) | 영역 주인들(`monster`·`player`·`map`·`ui-audio`·`net`) | 각자 worktree, 동시 | `escape-core` |
| ⑥ | **6** 캐릭터 계약 | `player-specialist` → `escape-items` | 순서대로 | `monster` |
| ⑦ | **7** 다시 재기(2.1~2.3) + 이 문서 갱신 | 메인 세션 | — | — |

### 10.3 단계마다 하는 검증
1. 메인 세션이 합쳐 커밋·푸시 → `tools/verify.py --sync-branch feature/gameplay-overhaul --expect-sha <커밋>`(PC 받아오기 → 전체 새로고침·컴파일 → Console 오류·경고 → EditMode 전체).
2. 새 파일의 `.meta`는 PC Unity가 만든 것을 **바이트 그대로** 가져와 커밋(GUID 유지).
3. Play Mode(10.1의 9·10): CandyForest 오프라인 쿠키 판·괴물 판, 바뀐 요청을 실제로 보내 상태·Console 확인 → 씬 저장하지 않음.
4. `pr_checks.py`(meta·photon·size·owners·body) → PR #2 본문 시험 표 갱신 → 새 리뷰어 리뷰를 PR #2에 올림 → 메일.

### 10.4 객체지향 4특성·스위치 확인 기준(단계마다 리뷰가 본다)
- 추상화: 새 경계는 인터페이스로(`IEscapeRequestHandler`·`IEscapeHost`·`IToolBehavior`·`IEscapeStateView`·`IEscapeSession`·`IRegionService`).
- 캡슐화: 사람별 표는 처리기 안에, 상태 쓰기는 `EscapeStateWriter`만, 공용 기록은 `IEscapeHost` 뒤에.
- 상속: 템플릿 부모 1단(`EscapeRequestHandler`·`ToolBehavior`), 나머지 `sealed`.
- 다형성: 요청·도구 `switch`를 등록 표 + 가상 호출로.
- 스위치: 새 코드는 `Net.*` 감싸는 층만 쓰고 Photon 타입을 쓰지 않는다(5단계 Photon 전용 어셈블리 안은 예외). 네트워크 형식(`EscapeOp`·`EscapeRequest`·`FormatVersion`) 불변 — 바꿔야 하면 멈추고 보고.

### 10.5 발견한 기존 버그 기록(고치지 않음, 진행하며 채움)
| # | 단계 | 내용 | 근거 |
|---|---|---|---|
| 1 | 1 정리 리뷰 | 모자 탈출은 든 것을 이륙 자리에 떨어뜨리고(§26 A), 탈출구·로켓 탈출은 상자로 돌려보낸다(§110 R) — 의도 확인 필요. 원본과 같음 | `HatEscapeHandler`(예전 `DropAll(trusted: true)` = `DropSites.Fixed`) |
| 2 | 1단계 Play Mode | 호박 마차 탑승 뒤 주인 화면이 목적지로 순간이동하지 않음. 방장 판정은 정상 — `PumpkinCarriageView` 범위. 시험 중 캐릭터를 transform으로 직접 옮긴 영향일 수 있어 사람이 직접 타서 확인 필요 | 1단계 Play Mode 시험(2026-12-01) |
| 3 | 3c·4·6 Play Mode | 술래 순간이동(바닥 뚜껑 `Hatch`)에서 올라오기 시간이 지나 `WarpRelease`된 뒤 술래가 뚜껑 아래로 떨어져(y −4.7) `FallGuard`가 스폰 자리로 되돌림. 방장 판정(`MonsterWarpHandler`)·쿨타임·기록 지우기는 정상. `MonsterWarpPresenter.Rise`·뚜껑 충돌체 범위. 에디터가 뒤에 있어 프레임이 드물던 영향일 수 있어 사람이 직접 순간이동해서 확인 필요 | Play Mode(2026-12-01, CandyForest 건물 0·1) |

### 10.6 진행 상황과 새 세션 이어받기(2026-12-02 기준, 브랜치 `feature/gameplay-overhaul` = PR #2)

> 새 세션은 이 절부터 읽는다. 사용량 때문에 **가벼운 방식**으로 이어 간다(`.claude/rules/03_Agents.md` "모델과 사용량 줄이기": 구현 Opus · 리뷰·검증 Sonnet, 리뷰 단계당 1명·diff만·작은 후속은 생략, Play Mode는 남은 일 끝에 한 번).

**끝난 것**
| 단계 | 결과 |
|---|---|
| ① 1b 준비 · ② 1b(판 흐름 12종)·1c(아이템 19종) · ③ 1 정리 | ✅ `EscapeAuthority` 2,360 → 약 1,570줄. Unity EditMode 878/876(새 실패 0), Play Mode(쿠키·괴물 판) ✅, 리뷰 4명 High 0 → 후속 반영, PR #2 리뷰 게시 |
| ④ 2 도구 전략(`Escape/Tools/`, 15종) | ✅ 주요 파일 `ToolKind` 분기 0. EditMode 891/889, 리뷰 High 0 |
| ④ 3a 상태 보기·쓰기 창구(`IEscapeStateView`·`EscapeStateWriter`) | ✅ EditMode 891/889, 리뷰 High 0 |
| ④ 5 Photon 전용 어셈블리(`02. Scripts/PhotonOnly/`, `TagOfChaos.Photon`) | ✅ 게임 어셈블리 Photon 참조 0. EditMode 892/890. **출시 정의(`NET_STEAM`만) 컴파일 오류 0, `TagOfChaos.Photon` 빠짐**(되돌림·git 깨끗 확인) |
| Play Mode(2·3a·5) | ✅ 스파이 역할·시작 캐릭터·itemTest 시작 아이템, 스케이트·호박 마차·스턴건(AI 기절)·물풍선·섬광탄·껌(웅덩이)·수색 폭탄·바주카 던지기, 보기 값 일치. Console 경고 0, 오류 1건은 Unity 엔진 내부(`JobTempAlloc … leak`, 스크립트 경로 없음) |
| 3b 판 흐름 쪽·아이템 쪽, 2·5단계 리뷰 후속, 괴물 `MonsterModifiers` 보기 인자 | ✅ 코드 커밋(`dcc2fd4e`) — Unity 검증 ✅(`d4931e23`: EditMode 892/894, 새 실패 0) |

| 3c(상태 쓰기 잠금) · 4(`IEscapeSession`) · 6(캐릭터 계약) | ✅ 2026-12-02 — 아래 표 |
| 7 다시 재기 | ✅ 10.7 — **8명 유지** |

**이번 세션(2026-12-01~02) 결과**
| 단계 | 커밋 | 내용 | 리뷰(Sonnet 1명, diff) |
|---|---|---|---|
| 3c escape-core | `a745f88e` | `EscapeState` 목록 16개 `internal`(새 `02. Scripts/AssemblyInfo.cs` — `InternalsVisibleTo`는 `TagOfChaos.Editor`·`TagOfChaos.EditorTests`만), `IEscapeHost.State` 삭제(처리기는 `Host.View`), `BombCooldownFor(IEscapeStateView)`, `ItemDropper`는 `() => Writer`, `LegacyRequestHandler` 삭제, 지킴 시험 `GameCode_WritesEscapeStateListsOnlyThroughWriter` | `escape-items`: High·Medium 0, Low 3(별칭·줄바꿈 쓰기 못 잡음 → 시험 주석에 한계 기록, 흔한 이름 오탐 가능, 옛 처리기 이름 검사는 형식만) |
| 3c escape-items | `d4b5681d` | `ItemDropper`의 옛 `Func<EscapeState>` 생성자 삭제(`Request101Tests`는 Writer를 넘김). 게임 코드의 직접 쓰기는 이미 0곳이었다 | 위와 함께 |
| 4 | `77e74cb6` | `IEscapeSession`·`EscapeSessions`(빈 세션 Null Object)·`EscapeManagerSession`(sealed 어댑터 — `EscapeManager`에 같은 이름의 정적 창구가 있어 계약은 감싸는 객체가 구현). 탈출 모드 밖 15개 파일 전환. 남은 `EscapeManager.Instance` 4곳은 조립 자리(`HideOrSeekPlayer.AttachEscapeMode`·`RuntimeNavMeshBaker`)와 `Dev/` 2개. 지킴 시험 2개 | `escape-core`: High·Medium 0, Low 3. 정적 질의 우회 → 지킴 시험 넓힘(`b4a7880d`, 리뷰 생략(작은 후속)). **동작 변화 예외 1**: 판이 없을 때 `GameRuleController.UpdateEscape`의 NRE가 사라짐(의도한 개선) |
| 6 | `deabc54f` | `IGameCharacter.IsBroken`·`IsDodgeInvulnerable`, `MonsterController`는 둘 다 `false`, 판정용 다운캐스트 6곳(`ToolUser` 2·`ProjectileSystem`·`KillRules`·`FallGuard` 2) 제거 | `monster`: High·Medium 0, Low 1(앞으로 `IRespawnable`이면서 `IGameCharacter`가 아닌 클래스가 생기면 `FallGuard` 부서짐 판정에서 빠짐) |
| 후속 | `50d8f7df`·`f257c38c`·`b9d232c9` | `Request1031Tests` 소스 문자열 기대값, `OWNERS`에 `AssemblyInfo.cs`, PC가 만든 `.meta` 2개(바이트 그대로) | 리뷰 생략(작은 후속) |

- **Unity 검증**: `50d8f7df` — 컴파일 ✅ · Console 오류 0·경고 0 · EditMode 897개 중 895 통과 · 새 실패 0 · 기존 실패 2(`known_failures.txt`). `b9d232c9` 받아오기·컴파일 ✅(시험 생략 — 코드 변경 없음).
- **Play Mode(CandyForest 오프라인, Photon 방식 잠깐 — 끝나고 `steam`으로 되돌림, 씬 저장 안 함)**: 쿠키 판 — 떨어뜨리기·줍기·모두 떨어뜨리기(쓰기 창구), 호박 마차(`ToolUser.Use`), 섬광탄 던지기(`ThrowHandler`) 승인, 세션·계약 질의 값 정상. 괴물 판 — 계약(`IsBroken`·`IsDodgeInvulnerable` = false), 순간이동 승인·쿨타임 거절, 건물 옆 폭탄 놓기 승인(남은 횟수 3→2). 판이 끝나면 `EscapeSessions.Current`가 `NoEscapeSession`으로 돌아옴. Console 스크립트 오류·경고 0(엔진 내부 `JobTempAlloc` 1건만). 기존 버그 후보 1건 → 10.5 #3.
- **검증·리뷰 담당**: Sonnet 사용량 한도로 마지막 재검증(`50d8f7df`)·Play Mode는 메인 세션이 `verify.py`·`tools/mcp.py`로 직접 했다.

**다음에 할 일**
1. 사용자: PR #2 병합(`feature/gameplay-overhaul` → `main`) — 그래야 어느 브랜치로 새 세션을 열어도 같은 담당자·규칙을 읽는다.
2. 10.5의 기존 버그 3건 — 사람이 직접 확인한 뒤 따로 계획·승인.
3. 리뷰 Low 정리(원하면): `AgentBoundaryTests`의 조립 자리 허용을 파일 단위 → 메서드 단위로, `EscapeSessions_WithoutMatch_IsInertNullSession`의 `Assert.Ignore` 대신 시험 전용 초기화.

**알아 둘 것**
- 작업 공간: 담당자 worktree는 **코드만 담은 가벼운 worktree**로 메인 세션이 만든다(전체 worktree는 11 GB라 디스크가 찬다): `git worktree add --no-checkout -b wt-<이름> .claude/worktrees/<이름> <커밋>` → `git -C … sparse-checkout set --no-cone '/.claude/' '/tools/' '/Plan.md/' '/Claude.md' '/.github/' '/TagOfChaos/Assets/02. Scripts/' '/TagOfChaos/Assets/Editor/' '/TagOfChaos/Packages/'` → `git -C … checkout wt-<이름>`. 담당자에게는 `isolation` 대신 그 경로만 쓰라고 지시한다.
- 새 파일의 `.meta`는 담당자가 만들지 않고, 검증으로 PC Unity가 만든 것을 바이트 그대로 가져온다(파일 끝 줄바꿈까지 그대로 — 다르면 PC 받아오기가 멈춤).
- 리뷰 결정 대기(사용자): `PhotonOnly/PhotonLeaveDefaults`는 값을 바꾸는 코드가 원래 없어 사실상 하는 일이 없음(남길지·지울지). 대기실 설정 창의 지역 칸이 Steam·Local에서도 보임(기존, 10.5에 추가 후보).
- 10.5 기존 버그: 모자 탈출 떨어뜨리는 자리, 호박 마차 주인 화면 순간이동(사람이 직접 확인 필요).

### 10.7 7단계 다시 재기(2026-12-02, 3.3 기준)

같은 방법으로 1단계 전(`ac4eaf3b`)과 지금(`b9d232c9`)을 쟀다. 결합도는 `02. Scripts`·`Editor`의 `.cs`(시험 제외)에서 파일마다 "다른 파일에 선언된 형 이름을 쓰는 (파일, 형) 쌍"을 센다 — 2.2의 숫자와는 방법이 달라 절댓값이 아닌 전후 비교로 본다.

| 담당자 | 파일(전→후) | 줄(후) | 비율(후) | 자기 참조 비율(전→후) |
|---|---:|---:|---:|---:|
| `map-specialist` | 97 → 97 | 21,438 | 20.8% | 46.7% → 43.9% |
| `escape-core` | 78 → 95 | 15,144 | 14.7% | 42.5% → **51.4%** |
| `escape-items` | 80 → 121 | 12,359 | 12.0% | 23.8% → 28.2% |
| `ui-audio-specialist` | 88 → 88 | 11,051 | 10.7% | 52.7% → 50.6% |
| `net-specialist` | 95 → 104 | 10,902 | 10.6% | 80.4% → 81.7% |
| `monster-specialist` | 76 → 76 | 9,465 | 9.2% | 31.1% → 30.8% |
| `player-specialist` | 73 → 73 | 7,298 | 7.1% | 43.9% → 42.3% |

- `escape-core → escape-items` 103 → 108(남은 것은 `ItemSO`·`ToolSO`·`ToolKind` 같은 데이터 형 — 판정 코드는 0). `escape-items → escape-core` 180 → 368: 파일이 41개 늘었고, 늘어난 참조의 대부분이 **계약**(`IEscapeHost` 27·`IEscapeStateView` 30·`EscapeRequestHandler` 19·`EscapeOp` 32·`EscapeRequest` 26)이다 — 아래(아이템)가 위(판 흐름)의 추상화를 부르는 바른 방향.
- 경계 지표: `EscapeAuthority` 2,360 → 1,587줄 · `ToolKind` 비교 약 100곳 → 22곳(전략 밖은 데이터·연출) · `EscapeState` 목록 직접 쓰기(게임 코드) 0 · 탈출 모드 밖 `EscapeManager.Instance` 36 → 4(조립 자리·개발 도구) · 판정용 `HideOrSeekPlayer` 다운캐스트 6 → 0(쿠키 전용 값 17곳은 남음) · 게임 어셈블리의 Photon 참조 0.
- 변경 기록(1단계 뒤 C# 커밋 25개, 시험만 바꾼 8개 제외 17개): 담당자 1명 11 · 2명 4 · 4명 2. 함께 바뀐 쌍 `escape-core`+`escape-items` 4(17개 중 24%), 그다음 각 2 이하. 단 이 기간 커밋은 구조 정리라 기능 요청의 대표값은 아니다.

**판단(3.3)**: **8명(B안) 유지.**
- C1: 모두 1만 5천 줄 안팎 이하(맵 빌더 제외) — `escape-items` 12,359줄이라 C안(도구/탈것·AI 분리) 검토 조건(1만 5천 줄) 미달.
- C2: `escape-items` 자기 참조 비율은 50% 아래지만, 다른 영역 참조가 구체 클래스가 아니라 계약으로 바뀌었다. `escape-core`는 처음으로 50%를 넘었다.
- C3·C4: `escape-core`+`escape-items` 함께 바뀜이 절반 아래(24%). 공유 뜨거운 파일(`EscapeAuthority`)의 아이템 코드는 0.
- 다음에 다시 잴 때: 기능 요청 커밋이 30개쯤 쌓이면 같은 스크립트(방법은 위)로 재고, `escape-items`가 1만 5천 줄을 넘으면 C안을 검토한다.


---

## 11. 하네스 운영 개선(2026-12-02 사용자 인터뷰·승인, A·B·C 적용 — 병합은 11.4대로 대기)

> 근거: `Plan.md/research.md` 13차 8장(H-01~H-09). 이번 범위는 A·B·C·F이고, D(담당자 정의 정리)와 E(계획 문서 색인)는 하지 않는다.

### 11.1 결정 사항
| # | 항목 | 결정 |
|---|---|---|
| Q1 | A. 종료 언어 검사 | `.claude/settings.json`에서 LLM 판정 프롬프트 훅 `Stop`·`SubagentStop`을 **삭제**한다. 질문할 때 한국어 안내를 넣는 `UserPromptSubmit`(`korean-context.mjs`)과 GitHub 리뷰 글을 검사하는 `PreToolUse`(`korean-review.mjs`)는 그대로 둔다. **새 스크립트는 만들지 않는다**(사용자: 한국어 번역은 크게 중요하지 않음) |
| Q2 | A. 적용 시점 | 이 브랜치에서 고친다. 이번 세션에는 적용되지 않고 다음 세션부터 적용된다(훅은 세션 시작 때 읽힘) |
| Q3 | B. 검증 담당 | 메인 세션이 `tools/verify.py`를 **Bash 백그라운드로 직접** 돌리고 결과 표(`verify.md`)만 읽는다. `unity-verifier` 정의는 "실패가 많거나 원인이 불분명할 때 분석하는 담당(Sonnet)"으로 줄여 남긴다 |
| Q4 | B. 검증 중 금지 | 검증하는 동안 (1) PC 받아오기 단계(`sync: 받아옴` 로그)가 끝날 때까지 푸시하지 않고, (2) 검증이 끝날 때까지 에디터를 바꾸는 MCP 호출(`execute_code` 쓰기·Play Mode·씬 저장)을 하지 않는다 |
| Q5 | B·C. 시험 모드 | 담당자의 "시험 모드"를 없앤다. 담당자는 리뷰할 때 **관련 시험 클래스 목록만** 돌려주고, 메인 세션이 목록을 합쳐 `verify.py --tests A,B,C`를 **한 번** 돌린다. 로컬과 원격(`@claude review`)에 똑같이 적용한다 |
| Q6 | C. 원격 리뷰 모델 | `claude-review.yml` 프롬프트에서 리뷰 담당자 호출에 `model: sonnet`을 명시한다. 메인(통합) 세션은 기본 모델 |
| Q7 | C. 리뷰 본문 | 리뷰 본문에 "담당자 \| 고른 시험 클래스 \| 결과(✅ 통과 / ❌ 실패한 시험 이름)" 표를 넣고, 그 아래에 `verify.py` 결과 표를 그대로 붙인다 |
| Q8 | F. 병합 절차 | 11.4대로 한다. 병합 방식은 **병합 커밋**(`merge_method=merge`) — 계획 문서가 개별 커밋 해시를 근거로 적기 때문에 스쿼시하지 않는다 |
| Q9 | F. 병합 시점 | A·B·C를 이 브랜치에 넣고 확인한 **뒤**. C는 병합 뒤 첫 `@claude review`로 확인한다 |
| Q10 | 문서 | 이 11장 |
| Q11 | 확인 방법 | C# 변경이 없으므로 Unity 검증과 코드 리뷰 담당자는 생략한다(`02_GitWorkflow.md` 8단계 "문서·설정만"). 메인 세션이 옛 문장 grep 0곳·JSON/YAML 문법·`pr_checks.py`로 확인한다 |

### 11.2 바꿀 파일
| 파일 | 바꾸는 것 |
|---|---|
| `.claude/settings.json` | `Stop`·`SubagentStop` 훅 삭제(A) |
| `.claude/rules/02_GitWorkflow.md` | 4단계 "`unity-verifier`가 한다" → 메인 세션 직접 실행 + 검증 중 금지(Q4), 8단계 리뷰어는 시험 클래스 목록을 돌려줌 → 메인이 한 번 실행(Q5) |
| `.claude/rules/03_Agents.md` | 모델 표의 검증 줄, "Play Mode/검증" 문장, 동시 작업 표의 "Unity 검증 — `unity-verifier`만", 일 나누는 절차 5번, 구현 요청 전체 흐름, `@claude review` 절(시험 모드 → 목록 합쳐 한 번), "남는 위험과 그물", 한국어 강제 절(`SubagentStop` 삭제 반영) |
| `.claude/agents/unity-verifier.md` | 역할을 "실패 분석"으로 줄임 |
| `.claude/agents/*.md`(담당자 7개) | "Unity 시험(시험 모드)" 절 → "리뷰할 때 관련 시험 클래스 목록을 보고에 적는다"(시험을 고르는 방법 1·2는 유지, 실행 3·4는 삭제). 공통 규칙의 "`unity-verifier`의 일·시험 모드" 문장 정리 |
| `.github/workflows/claude-review.yml` | 1단계: 리뷰 담당자를 `model: sonnet`으로, 시험 클래스 목록을 돌려받음. 3단계: 담당자별 시험 모드 → 메인이 합친 목록으로 `verify.py --sync-branch … --expect-sha … --tests …` 한 번. 4단계: 리뷰 본문에 Q7 표 |
| `.github/pull_request_template.md`, `.github/workflows/pr-checks.yml` | `unity-verifier` 언급이 있으면 표현만 맞춤 |

### 11.3 단계와 확인
1. 위 파일 수정(메인 세션).
2. 확인: `grep -rn "unity-verifier만\|시험 모드\|Stop\b" .claude .github` 결과를 읽어 옛 규칙이 남지 않았는지 본다. `python3 -m json.tool .claude/settings.json`, YAML 읽기 검사, `python3 tools/pr_checks.py --base origin/main --body-file <PR 본문>`.
3. 커밋·푸시 → PR #2 본문 갱신(리뷰 생략 사유, C는 병합 뒤 확인).
4. 사용자 승인 뒤 11.4로 병합.

### 11.4 병합 절차(메인 세션이 할 때)
1. **병합 전 확인**: HEAD 기준 `verify.py` 전체 0(컴파일·Console·EditMode) — 이번 변경은 C#이 없으므로 마지막 C# 커밋(`50d8f7df`)의 통과 결과를 쓰고 그 뒤 커밋이 문서·설정뿐임을 `git diff --stat`으로 보인다 · `pr_checks.py` 통과 · PR #2 본문 시험 표 최신 · 열린 리뷰 지적 중 High 0.
2. **사용자 명시 승인**: 채팅으로 "PR #2 병합해"를 받는다(`02_GitWorkflow.md` 금지 사항 — 승인 없이 병합하지 않는다).
3. **병합**: `gh api -X PUT repos/Zoselro/3DTagOfChaos/pulls/2/merge -f merge_method=merge`.
4. **병합 뒤**: `main`을 받아 병합 커밋 확인. 작업 브랜치 `feature/gameplay-overhaul`은 지우지 않는다(PC 프로젝트가 이 브랜치에 있음). 이후 이 브랜치의 새 커밋은 **새 PR**로 올린다.
5. **다음 세션 확인**: `main`에서 연 새 세션에서 담당자 8명이 이름으로 불리는지, `Stop` 훅이 없어졌는지, 첫 `@claude review`가 Sonnet 리뷰 + 시험 한 번 + 시험 목록 표로 도는지 확인한다.

### 11.5 위험
| 위험 | 대응 |
|---|---|
| 담당자 보고가 영어로 와도 다시 쓰게 하지 않는다(`SubagentStop` 삭제) | `UserPromptSubmit` 안내와 담당자 정의의 "한국어로 보고" 문장이 남는다. GitHub 리뷰 글은 `korean-review.mjs`가 계속 막는다 |
| 규칙 문장 하나가 옛 내용으로 남아 담당자가 시험을 직접 돌림 | 11.3의 grep 확인 |
| 원격 리뷰 YAML·프롬프트 실수는 병합 전에 확인할 수 없음 | 병합 뒤 첫 `@claude review`로 확인. 실패하면 새 PR로 고친다 |
| 시험을 합쳐 돌리면 실패 책임이 흐려짐 | Q7 표 |
| `main` 보호 규칙을 확인하지 못함(권한 403) | 병합 API가 거절하면 이유를 보고하고 사용자가 GitHub에서 병합 |
