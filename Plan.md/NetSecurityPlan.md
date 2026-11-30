# 클라이언트 조작 보안 재점검 계획 (2026-11-26)

> 배경: 사용자 질문 "다른 컴퓨터 클라이언트에서도 방장 및 다른 조작이 가능한 것 아니야?"(2026-11-26, 무지개 상자 멀티 시험 중 — 에디터가 1번인데 방장이 2번이었음).
> 앞선 보안 작업 `Plan.md/AuditFixPlan.md`(S-01~S-15, 2026-10-12 ✅)를 바탕으로, 그 뒤에 늘어난 기능(탈출 모드 §25~, 거대 괴물, 바주카, 무지개 상자 내려찍기, 접착 녹음기 등)까지 다시 점검했다.
> 원칙: 실제 코드를 읽고 쓴다. 객체지향 4가지 — 캡슐화·추상화·상속·다형성. 단계마다 ✅.

## 목차
0. 요약
1. 지금 막혀 있는 것(AuditFixPlan 적용 결과)
2. 다시 점검한 결과 — 남은 조작 경로 N-01~N-10
3. 해결 방법 비교(A 강화 / B 서버 플러그인 / C 서버 권위)
4. 권장 로드맵
5. A단계 상세 설계(코드 스니펫)
6. B단계 개요(Photon Server Plugin)
7. 질문

---

## 0. 요약

- **결론: 네, 가능하다.** 이 게임은 Photon Cloud(서버 플러그인 없음)를 쓴다. 이 구조에서는 서버가 게임 규칙을 모른다. 조작된 클라이언트는 다음을 할 수 있다.
  1. 스스로 방장이 될 수 있다(`SetMasterClient`는 "지금 방장 번호가 맞으면 바꿔라" CAS만 보냄).
  2. 방 속성·남의 플레이어 속성을 쓸 수 있다.
  3. 방 속성과 모든 캐릭터 위치를 **읽을 수** 있다. 스파이 명단, AI 경로, 판 상태 전체가 그렇다.
- **이미 막아 둔 것이 많다(1장).** 방장 되찾기, 권위 속성 되돌리기, 사망·탈출의 방장 확정, RPC·이벤트 보낸 사람 검사, 술래 캐릭터 생성 제한, 이동 이상 감지가 있다. 그래서 정직한 방장이 있는 판에서 "남을 즉사", "가짜 탈출" 같은 큰 조작은 대부분 되돌려진다.
- **남은 큰 구멍은 세 가지다(2장).**
  - **N-01 방장을 끝까지 쥐는 조작자**: 되찾기 다툼이 10초에 3번을 넘으면 정직한 쪽이 멈춘다.
  - **N-03 정보 엿보기**: 스파이가 누군지, 어느 쿠키가 AI인지, 벽 너머 위치를 볼 수 있다. 숨바꼭질의 핵심이 무너진다.
  - **N-04 이동 조작**: 속도·순간이동은 감지만 하고 이동 자체는 그대로 다른 화면에 보인다.
- **클라이언트 쪽 코드만으로는 끝까지 막을 수 없다.** 근본 해결은 서버가 판정·검증하는 것이다.
- **권장안(4장).**
  - 지금 바로: A단계(작은 강화 + 빌드 변조 난이도 올리기, 1~2일).
  - 공개 서비스 전: B단계(Photon Server Plugin으로 쓰기 권한·방장 교체를 서버가 검사).
  - 정보 엿보기(N-03)까지 막으려면 C단계(서버 권위 + 관심 영역)가 필요하다. C는 구조를 다시 짜는 큰 작업이다.

---

## 1. 지금 막혀 있는 것(AuditFixPlan 적용 결과, 2026-10-12 ✅ + 이후 기능의 자체 검사)

| 영역 | 막는 장치(코드) | 효과 |
|---|---|---|
| 방장 가로채기 | `Monster/MasterClientPolicy.cs` — 정책상 자격자(괴물 아닌 최선 입장자)가 0.5초 뒤 되찾음 | 정직한 자격자가 있으면 되돌림 |
| 방장 전용 방·플레이어 속성 | `Core/AuthorityProps.cs`(방장만 쓰기, 기댓값 기억) + `Core/RoomPropertyGuard.cs`(남이 바꾸면 되돌림, `[NetGuard] … restoring`) + `Core/NetKeys.cs` 쓰기 권한 표(`Scope.Writer`) | 정직한 방장이 있으면 되돌림 |
| 사망·탈출·잡은 수 | 방장 확정(AuditFixPlan §8). 예: `EscapeAuthority.FellFromSky`는 방장 위치 기록으로 판정 | 본인이 쓴 값은 판정에 안 씀 |
| 탈출 모드 요청 | `EscapeManager.ReceiveRequest` → `EscapeAuthority.Handle` — 보낸 사람 번호(서버가 붙임)·역할·거리(`IsNear`)·간격 검사. 예: `RainbowHit`(술래·5.5 m·1.5초) | 위조 요청 거절 |
| 요청 재전송 | `RequestSeqWindow` 순번 — 같은 요청 두 번 처리 안 함 | 중복 처리 없음 |
| RPC 12개 | 모두 `info.Sender` 검사(소유자 또는 방장만). 예: `StruggleMotion`·`DashIntent`·`SlamStart`는 소유자만, `GrabKillRejected`는 방장만 | 남의 캐릭터 연출 위조 불가 |
| 이벤트 | `EscapeNotice`·`ToolHit`·`ProjectileSpawn`은 방장 발신만(`SentByMaster`) | 판정 결과 위조 불가 |
| 술래 캐릭터 생성 | `MonsterController`가 괴물로 정해진 사람이 만든 것만 남김(:226) | 술래 복제 불가 |
| 이동 이상 | `EscapeAuthority` NetGuard — 1초에 비정상 거리·지구력 초과 감지 → 그 사람 탈출 요청 잠시 무시 | 원격 조작 일부 차단 |
| 목소리 | `Escape/VoiceStore.cs` — 조각 최대 16개·조각당 8 KB(합 128 KB) | 거대 데이터 차단 |

---

## 2. 다시 점검한 결과 — 남은 조작 경로

| ID | 조작 | 지금 코드(근거) | 피해 | 심각 | 막는 방법 |
|---|---|---|---|---|---|
| **N-01** | **방장을 끝까지 쥠** — 되찾기 코드를 끈 조작 클라이언트가 `SetMasterClient(자기)`를 계속 보냄 | `MasterClientPolicy` 되찾기는 10초에 3번 넘으면 기록만 남기고 멈춤(다툼 방지) | 판정·탈출·결과 전부 조작 | **Critical** | A: 다툼 감지 → 판 중단·투표 강퇴 / **B: 서버가 방장 교체를 정책으로만 허용** |
| **N-02** | 권위 속성 반복 덮어쓰기 | `RoomPropertyGuard`가 되돌리지만, 조작자가 계속 쓰면 값이 깜빡이고 대역폭 소모 | 판 상태 순간 오염, 렉 | High | A: 반복 위반자 판정 → 강퇴 / **B: 서버가 쓰기 권한 검사(NetKeys 표)** |
| **N-03** | **정보 엿보기** | 방 속성은 누구나 읽음: `SpyActorNumbers`(스파이 명단), `DR_<id>`(AI 경로 → 진짜 쿠키 판별), `EscapeState`(스파이 상자 내용·재료 위치 전부). 모든 캐릭터 위치가 모두에게 전송됨 | 스파이 정체·진짜 쿠키·숨은 위치가 보임(월핵) | **High** | A(일부): 스파이 명단을 본인에게만 개별 이벤트로 / **C만 근본**(서버가 보이는 것만 보냄) |
| **N-04** | 이동 조작(속도·순간이동·벽 통과) | 이동은 소유자 권위(`NetworkTransformSync`). NetGuard는 탈출 요청만 1초 무시, 이동 자체는 그대로 보임 | 술래를 쉽게 따돌림, 벽 속 숨기 | High | A: 반복 위반 시 방장이 위치 보정 요청·강퇴 투표 / C: 서버 이동 판정 |
| **N-05** | 판정 창 악용 | 잡기·AI 잡기는 "본 위치·시각"을 받아 되감기 창 안에서 판정(`DecoyWithinReach`, `GrabKillAuthority`) | 창 끝까지 범위를 늘린 원거리 잡기 | Medium | A: 창 축소·위반 누적 기록 |
| **N-06** | 내려찍기 연출 남발(§110 W, 새 기능) | `MonsterController.SlamStart` RPC — 소유자 검사는 있으나 간격 제한 없음(판정 `RainbowHit`은 1.5초 간격) | 포효 소리 도배 | Low | A: 원격에서 2초 안 재요청 무시 |
| **N-07** | 접착 녹음기 목소리 남용 | `VoiceClip`(코드 14) 크기 제한만, 보내는 횟수·내용 제한 없음 | 욕설·소음 반복 | Medium(사회적) | A: 보낸 사람당 판마다 1회·속도 제한, 플레이어별 음소거 |
| **N-08** | 요청 폭주(DoS) | `EscapeRequest`·RPC를 초당 수백 번 | 방장 CPU·대역폭 → 전원 렉 | Medium | A: 보낸 사람별 초당 한도 / B: 서버 속도 제한 |
| **N-09** | 클라이언트 변조가 쉬움 | 빌드 설정 `Mono2x`, 스트리핑 꺼짐 → dnSpy로 C# 그대로 열고 고침 | 위 조작들의 진입 장벽이 낮음 | Medium | A: **IL2CPP + 스트리핑**(장벽 상승, 완전 차단 아님) |
| **N-10** | 조작 시도 기록이 흩어짐 | `[NetGuard]` 경고가 각자 콘솔에만 | 신고·제재 근거 없음 | Low | A: 방장이 위반 요약을 판 결과에 남김 |

---

## 3. 해결 방법 비교

| | **A. 클라이언트 강화(지금 구조 유지)** | **B. Photon Server Plugin** | **C. 서버 권위(전용 서버)** |
|---|---|---|---|
| 무엇 | 속도 제한·위반 누적·투표 강퇴·IL2CPP·정보 일부 숨김 | Photon 서버에 C# 플러그인: 속성 쓰기 권한, 방장 교체 정책, 이벤트 속도 제한을 **서버가** 검사 | Unity 헤드리스 서버(예: Photon Fusion Server mode)가 판정·이동·보이는 것을 결정 |
| 막는 것 | N-05~N-10, N-02·N-04 일부 | **N-01·N-02·N-08 완전**, N-03 중 속성 엿보기는 **아님**(서버가 읽기는 막지 않음, 필요하면 키별로 숨기는 플러그인 추가 가능) | 전부(N-03 월핵 포함, 관심 영역) |
| 비용 | 개발 1~2일, 추가 비용 없음 | **Photon Enterprise Cloud 계약 또는 자체 Photon Server 호스팅**(유료), 플러그인 개발 1~2주 | 서버 호스팅 상시 비용, 네트워크 코드 대부분 재작성(수개월) |
| 게임 코드 변화 | 작음 | 작음 — 지금의 방장 권위 구조를 그대로 두고 서버가 "문지기"만 함 | 큼 — 방장 권위 → 서버 권위 전환 |
| 위험 | 조작된 방장은 여전히 막지 못함 | Photon 계약·운영 | 일정·비용 |

---

## 4. 권장 로드맵

1. **지금(친구끼리 시험·소규모 공개)** — A단계 전부(5장). 1~2일.
2. **공개 서비스 전** — B단계(6장). 방장 가로채기·권위 속성 위조·요청 폭주를 서버에서 끊는다. 지금 구조를 거의 그대로 쓸 수 있어 가성비가 가장 좋다.
3. **경쟁적·대규모 서비스로 갈 때만** — C단계. 정보 엿보기(월핵·AI 판별)는 C만 근본적으로 막는다.

---

## 5. A단계 상세 설계

### A1 보낸 사람별 속도 제한(N-06·N-07·N-08) — 추상화·다형성

```csharp
// Core/RateLimits.cs — 받는 쪽이 "이 사람의 이 종류 요청"을 얼마나 자주 받을지(추상화)
public interface IRateLimit { bool Allow(int sender, double now); }

// 토큰 통: 초당 rate개, 최대 burst개(캡슐화 — 보낸 사람별 상태는 안에만)
public sealed class TokenBucket : IRateLimit
{
    private readonly float rate, burst;
    private readonly Dictionary<int, (float tokens, double at)> bySender = new Dictionary<int, (float, double)>();
    public TokenBucket(float rate, float burst) { this.rate = rate; this.burst = burst; }
    public bool Allow(int sender, double now)
    {
        var (t, at) = bySender.TryGetValue(sender, out var s) ? s : (burst, now);
        t = Mathf.Min(burst, t + (float)(now - at) * rate);
        bool ok = t >= 1f; if (ok) t -= 1f;
        bySender[sender] = (t, now);
        return ok;
    }
}

// 최소 간격(내려찍기 연출 등)
public sealed class MinInterval : IRateLimit
{
    private readonly double seconds; private readonly Dictionary<int, double> last = new Dictionary<int, double>();
    public MinInterval(double seconds) { this.seconds = seconds; }
    public bool Allow(int sender, double now)
    {
        if (last.TryGetValue(sender, out double t) && now - t < seconds) return false;
        last[sender] = now; return true;
    }
}

// 사용처
// EscapeManager.ReceiveRequest: if (!requestLimit.Allow(r.Sender, PhotonNetwork.Time)) { violations.Note(r.Sender, Violation.Flood); return; }   // 초당 20, 묶음 40
// MonsterController.SlamStart:  if (!slamLimit.Allow(info.Sender.ActorNumber, PhotonNetwork.Time)) return;                                       // SlamRules.Seconds
// VoiceStore 받기:               if (!voiceLimit.Allow(sender, PhotonNetwork.Time)) return;                                                     // 판마다 1회(간격 60초)
```

### A2 위반 누적 → 방장 판단 → 투표 강퇴(N-01·N-02·N-04·N-05·N-10) — 상속

```csharp
public enum Violation : byte { MasterGrab, ForeignPropWrite, Teleport, Overrun, Flood, ReachWindow }

// 위반 종류마다 무게가 다르다(상속·다형성): 방장 가로채기는 한 번에 무겁게, 이동 이상은 누적
public abstract class ViolationRule
{
    public abstract Violation Kind { get; }
    public abstract float Weight { get; }
}
public sealed class MasterGrabRule : ViolationRule { public override Violation Kind => Violation.MasterGrab; public override float Weight => 5f; }
public sealed class TeleportRule  : ViolationRule { public override Violation Kind => Violation.Teleport;   public override float Weight => 1f; }

// 캡슐화: 누가 얼마나 어겼는지는 ViolationLedger만 안다. 임계값을 넘으면 모두에게 "의심 플레이어" 알림 + 대기실 투표 강퇴 버튼
public sealed class ViolationLedger
{
    public const float SuspectScore = 5f;
    private readonly Dictionary<int, float> score = new Dictionary<int, float>();
    public event System.Action<int> Suspected;
    public void Note(int actor, ViolationRule rule)
    {
        score[actor] = (score.TryGetValue(actor, out float s) ? s : 0f) + rule.Weight;
        if (score[actor] >= SuspectScore) Suspected?.Invoke(actor);
    }
}
```
- **N-01 보강:** `MasterClientPolicy`의 되찾기 다툼(10초 3회)을 `MasterGrabRule`로 기록한다. 판을 멈추고 "방장 다툼 — 플레이어 X" 알림 후 투표 강퇴를 띄운다. 강퇴는 이미 있는 `LobbyKick`을 쓴다.
- **N-02 보강:** `RoomPropertyGuard` 되돌림이 같은 사람으로 반복되면 `ForeignPropWrite`로 기록한다.
  - 보낸 사람을 알 수 있는 경로(`WrittenByMaster` 확인)에서만 기록하고, 모르면 기록하지 않는다(오탐 방지).
- **N-04·N-05 보강:** NetGuard 경고를 `Teleport`·`Overrun`·`ReachWindow`로 누적한다.
- **N-10:** 판 결과 화면에 "의심 기록" 줄을 둔다(방장만 씀).

### A3 정보 일부 숨기기(N-03 완화)

- **스파이 명단:** `SpyActorNumbers` 방 속성을 그만 쓴다. 방장이 스파이 본인에게만 대상 지정 이벤트로 알린다(`RaiseEventOptions.TargetActors`).
  - 단, 방장이 판정에 쓰는 명단은 방장만 들고, 방장이 바뀌면 이어받기에 넣는다(`EscapeState` 안 방장 전용 칸 → 이것도 방 속성이라 읽힘). → **결정 필요(Q2)**: 완전히 숨기려면 B·C가 필요하다.
- **AI 경로 `DR_<id>`:** 경로를 시드만 공유하고 모든 화면이 같은 규칙으로 만든다면, 여전히 "어느 번호가 AI인지"는 알 수 있다. 근본적으로는 C. → A에서는 손대지 않는다.
- **월핵(벽 너머 위치):** C만 가능하다. A에서는 하지 않는다.

### A4 빌드 변조 장벽(N-09)

- `PlayerSettings` Standalone: Scripting Backend `IL2CPP`, Managed Stripping `Medium`, `GameVersion`을 올린다(옛 빌드와 섞이지 않게).
- 확인할 것:
  - Photon·리플렉션을 쓰는 코드(`MCP` 개발 도구는 에디터 전용)가 스트리핑에 지워지지 않는지 — `link.xml` 필요 시 추가
  - 빌드 시간 증가
- (선택) 난독화 도구는 효과 대비 유지비가 커서 권장하지 않는다.

### A 시험

- `NetSecurityTests`:
  - `TokenBucket`·`MinInterval` 경계
  - `ViolationLedger` 임계
  - 원격 `SlamStart` 2초 안 무시
  - 목소리 판마다 1회
- 멀티 시험(사용자, 빌드 4개):
  1. 조작 시뮬레이션 개발 키(에디터 전용)로 방장 가로채기 반복 → 판 중단·투표
  2. 요청 폭주 → 렉 없음
  3. IL2CPP 빌드 정상 동작

---

## 6. B단계 개요(Photon Server Plugin)

- **준비:** Photon Enterprise Cloud(플러그인 허용 요금제) 또는 자체 Photon Server(Windows 서버 호스팅). 플러그인은 .NET C# 클래스 라이브러리다.
- **서버가 할 일(문지기):**
  - `BeforeSetProperties`: 쓰는 사람이 키의 쓰기 권한(`NetKeys` 표의 `Writer.Master`·`Writer.Self`)에 맞는지 검사, 아니면 거절. `MasterClientId` 변경은 정책(괴물 아닌 최선 입장자)과 같을 때만 허용. → **N-01·N-02 완전 차단**
  - `OnRaiseEvent`: 이벤트 코드별 보낸 사람 자격·속도 제한. → **N-08 완전 차단**
  - (선택) 특정 방 속성 읽기 숨김: 스파이 명단처럼 비밀인 값은 속성 대신 플러그인이 대상에게만 보낸다. → **N-03 일부**
- **게임 쪽 변화:**
  - `NetKeys` 쓰기 권한 표를 플러그인과 같이 쓰도록 JSON으로 내보내는 편집기 도구를 만든다(한 곳에서 관리).
  - `PhotonServerSettings`의 서버 주소를 바꾼다.
  - 플러그인 이름을 방 만들기 옵션에 지정한다.
- **유지:** 지금의 클라이언트 쪽 검사(1장)는 그대로 둔다(겹겹이 방어).

---

## 7. 질문

- **Q1** 지금 목표가 "친구끼리 시험"인가요, 아니면 "공개 서비스"인가요? 공개라면 B단계를 일정에 넣을지 정해야 합니다.
- **Q2** 스파이 명단을 방 속성에서 빼면 방장 교체 때 이어받기가 복잡해집니다. A에서 완화만 할까요, 아니면 B(플러그인)에서 처리할까요?
- **Q3** 의심 플레이어 처리를 어떻게 할까요? ① 알림만, ② 알림 + 투표 강퇴(권장), ③ 자동 강퇴.
- **Q4** IL2CPP 전환(빌드 시간이 늘어남)을 지금 할까요, 아니면 출시 직전에 할까요?
