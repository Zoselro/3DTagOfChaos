# 효과음 교체 계획 — `F:\3DTagOfChaos\효과음` 13개 (2026-11-23)

> 근거: 받은 파일 13개를 파형까지 분석했고, 소리를 내는 코드·`SoundCatalog.asset`(Unity에서 직접 읽음)·`SoundReplacementList.md`의 교체 규칙을 대조했다. 경로는 따로 적지 않으면 `Assets/02. Scripts/` 기준이다.
> 상태: ⬜ 대기 · ✅ 완료 · ⏸ 결정 대기. **✅ P0~P5·P7 완료(2026-11-23), P6 사용자 듣기 확인 대기.** 결과는 7장.
> **결정(2026-11-23)**: Q1 ②(공격 소리에서 가장 센 0.4초[0.31~0.71 s] + 발이 닿는 0.4초 지점에 쿵) · Q2 ①(앞 덩어리 → `MonsterGrab` 1.5초, 찍는 덩어리 → `MonsterSquash`) · Q3 3D(거리에 따라 작아짐, 시작값 8–120 m) · 쿵 = `WitchStep_1`이 아니라 **새로 합성한 쿵**(시험본 A·B·C 중 사용자 선택 대기) · Q4 껌 수류탄만 새 소리(`GumBurst`), 슬라임 '철퍽'(`GumSplat`)은 그대로 · Q5 물풍선 터짐 소리는 세 곳 모두(맞은 곳·갇히는 순간·물방울이 터질 때), 헬리콥터 모자는 본인 2D·다른 사람 3D.

---

## 0. 요약

- 요청 13건 중 **파일만 바꾸면 되는 것은 6건**이다: 스턴건, 던지기, 물풍선 터짐, 섬광탄, 촉수 돌진, 술래 발소리.
- 그런데 그중 섬광탄·물풍선·술래 발소리의 소리 ID는 **다른 곳과 함께 쓰이고 있다**. 그래서 먼저 공유를 풀어야 한다.
  - `FlashBang`(섬광탄)과 `BalloonSplash`(물풍선 터짐)는 콜라 대포와 하늘 대포가 쏠 때도 함께 재생된다.
  - `MonsterStep`(술래 발소리)은 거대 괴물 발소리로도 쓰인다.
  - 공유를 풀지 않고 파일만 바꾸면, 대포를 쏠 때 섬광탄 소리와 물풍선 소리가 나고, 거대 괴물이 술래 발소리를 낸다.
- **새 소리 ID가 6개 필요하다.**
  - `GiantStep`·`GiantAttack`: 거대 괴물 발소리·공격
  - `HeliHatRotor`: 헬리콥터 모자. **지금은 소리가 아예 없다.**
  - `ColaCannonFire`·`SkyCannonFire`: 콜라 대포·하늘 대포
  - `GumBurst`: 껌 수류탄. 지금은 슬라임 캐릭터가 떨어지는 소리와 같은 ID를 쓴다.
- **받은 파일은 그대로 넣을 수 없다.** 48 kHz 스테레오 MP3이고, 피크가 −0.1 dB까지 올라가며, 앞뒤에 무음이 있다. 발소리 파일에는 발걸음이 여러 번 들어 있다. 그래서 규칙(`SoundReplacementList.md` 1.4: WAV 44.1 kHz 16-bit 모노, 피크 −3 dBFS 이하, 앞뒤 무음 최소, 끝 페이드)에 맞춰 잘라 변환한다.
- **결정이 필요한 것**(6장): 거대 괴물 공격 소리의 "끝의 쿵" 타이밍(Q1), 술래 공격 소리 6초를 동작 2.63초에 맞추는 방법(Q2), 쿵에 쓸 원본(Q3) 등 5가지.

---

## 1. 받은 파일 분석

모두 48 kHz 스테레오 192 kbps MP3다. 소리 구간은 50 ms 창으로 쟀다.

| 파일 | 길이 | 피크 | 소리 구간 | 특이점 |
|---|---:|---:|---|---|
| 마녀가 소환한 괴물 발소리 | 3.02 s | −2.6 dB | 0.20 · 1.25 · 2.30 s | **발걸음 3번**이 한 파일에 있음 |
| 괴물이 공격하는 소리 | 3.02 s | −1.7 dB | 0.20 ~ 2.70 s | 길게 이어지는 한 덩어리 |
| 스턴건 쏠 때 효과음 | 1.03 s | −1.1 dB | 0.00 ~ 0.35 s | 뒤 0.6 s 무음 |
| HeavenOfBakery 대포 소리 | 3.02 s | −9.3 dB | 0.00 ~ 2.55 s | 다른 파일보다 약 7 dB 작음 |
| 콜라 대포 소리 | 3.02 s | −1.1 dB | 0.00 ~ 1.80 s | |
| 헬리콥터 모자 효과음 | 3.02 s | −16.3 dB | 0.00 ~ 3.00 s (끊김 없음) | 반복음 재료. 매우 작음, 앞뒤 음량이 비슷함(735 → 881 RMS) |
| 껌 수류탄 터지는소리 | 3.02 s | −1.6 dB | 0.00 ~ 2.35 s | |
| 던지는 소리 | 3.02 s | −1.8 dB | 0.35 ~ 1.25 s | **앞에 0.35 s 무음** — 그대로면 던진 뒤 늦게 들림 |
| 물풍선 터지는소리 | 3.02 s | −0.1 dB | 0.10 ~ 1.10 s | 피크가 너무 높음 |
| 섬광탄 터지는 소리 | 3.02 s | −2.2 dB | 0.00 ~ 1.40 s | |
| 술래 발소리 | 3.02 s | −1.3 dB | 0.65 · 1.80 s | **발걸음 2번** |
| 술래 촉수 돌진 | 2.04 s | −2.7 dB | 0.10 ~ 1.05 s | |
| 술래 공격소리 | 6.02 s | −1.5 dB | 0.30 ~ 3.40 s, 4.05 ~ 5.15 s | **두 덩어리**(긴 소리 + 찍는 소리) |

13개는 해시가 모두 달라 서로 다른 소리다. 크기가 73,197바이트로 같은 파일이 9개인데, 같은 3초 길이로 만들어졌기 때문이다.

---

## 2. 요청별로 지금 재생되는 소리와 할 일

| # | 요청 | 지금 재생되는 ID · 위치 | 같은 ID를 쓰는 다른 곳 | 할 일 |
|---|---|---|---|---|
| 1 | 마녀가 소환한 괴물 발소리 | `MonsterStep` · `Escape/Giant/GiantPresenter.cs:155` `Footsteps`(0.5 s마다) | **술래 발소리**(`Audio/MonsterAudio.cs:38`) | **새 ID `GiantStep`**(220). 파일의 3걸음을 잘라 `GiantStep_1~3` |
| 2 | 스턴건 쏠 때 | `StunFire` · `Escape/ToolUser.cs:164` `UseSound`(쏜 사람 2D: `ToolUser.cs:194`, 다른 사람 3D: `ToolHitReceiver.cs:44`) | 없음 | **파일만 교체** `Tool/StunFire.wav` |
| 3 | HeavenOfBakery 대포 | `FlashBang` + `BalloonSplash` 두 개를 함께 · `Escape/SkyCannonView.cs:175-176` `Fire` | 섬광탄·물풍선 | **새 ID `SkyCannonFire`**(524). 두 줄 → 한 줄 |
| 4 | 콜라 대포를 쏠 때 | `FlashBang` + `BalloonSplash` · `Escape/ColaCannonView.cs:138-139` `Fire` | 섬광탄·물풍선 | **새 ID `ColaCannonFire`**(523). 두 줄 → 한 줄. 설치할 때 소리(`PortalOpen`, `ToolUser.cs:167`)는 그대로 |
| 5 | 헬리콥터 모자 | **없음** — `Escape/HatFlight.cs`에 소리 코드가 없다 | — | **새 ID `HeliHatRotor`**(522) 반복음. 비행 시작에 켜고 끝나면 끈다 |
| 6 | 껌 수류탄 터지는 소리 | `GumSplat` · `Escape/ToolHitReceiver.cs:117` | **슬라임 캐릭터가 떨어질 때 '철퍽'**(`ColorTag/CookieLifeStatePresenter.cs:333`) | **새 ID `GumBurst`**(614). `GumSplat`은 슬라임 쪽에 남긴다(Q4) |
| 7 | 물풍선·수류탄 등 던지는 소리 | `BalloonThrow` · `ToolUser.UseSound` 기본값(쏜 사람 2D), `Projectile/ProjectileSystem.cs:346`(다른 사람 3D), `NoiseBombPresenter.cs:148`(술래 수색 폭탄) | 없음 — 던지기에만 쓰인다 | **파일만 교체** `Tool/BalloonThrow.wav`(앞 무음 0.35 s 잘라냄). 물풍선·섬광탄·껌 수류탄·수색 폭탄 모두 이 소리 |
| 8 | 물풍선 터지는 소리 | `BalloonSplash` · `ToolHitReceiver.cs:129`(맞은 곳), `WaterBubbleView.cs:108`(갇힌 물방울이 터짐), `StunReceiver.cs:49`(물방울에 갇히는 순간) | **콜라·하늘 대포**(3·4번에서 뺀다) | **파일만 교체** `Tool/BalloonSplash.wav`. 대포를 분리한 뒤에는 물풍선 관련 3곳만 남는다(Q5) |
| 9 | 섬광탄 터지는 소리 | `FlashBang` · `ToolHitReceiver.cs:103` | **콜라·하늘 대포**(3·4번에서 뺀다) | **파일만 교체** `Tool/FlashBang.wav`. 맞은 사람 본인의 '삐~'(`FlashRing`)는 그대로 |
| 10 | 술래 발소리 | `MonsterStep` · `MonsterAudio.cs:38`(0.5 s마다) | 거대 괴물(1번에서 뺀다) | **파일만 교체**. 2걸음을 잘라 `MonsterStep_1·_2`. 기존 `_1~_3` 3개는 백업으로 옮긴다 |
| 11 | 술래 촉수 돌진 | `MonsterDash` · `MonsterAudio.cs:28`(돌진 상태 진입) | 없음 | **파일만 교체** `Character/MonsterDash.wav` |
| 12 | 술래 공격 소리 | `MonsterGrab` · `MonsterAudio.cs:29`(잡기 시작) + `MonsterSquash`(누르는 순간 1.53 s) · `CookieLifeStatePresenter.cs:164`, `DecoyView.cs:254` | 없음 | 6 s 파일을 잡기 동작(2.63 s)에 맞춰 나눈다 — **Q2** |
| 13 | 마녀가 소환한 괴물 공격 + 끝에 '쿵' | `WitchStep`(마녀 발소리, 2D) · `GiantPresenter.cs:173` `StompImpact`(발이 닿는 순간) | **마녀 발걸음**(`WitchPresenter.cs:292`) | **새 ID `GiantAttack`**(221) = 공격 소리 + 끝에 쿵. 재생 시점 — **Q1** |

### 2.1 추가로 확인한 것
- **거대 괴물 밟기는 지금 맵 전체에 2D로 들린다.** 마녀 발소리 `WitchStep`이 `Flat2D`(카탈로그)라서 `PlayAt`으로 불러도 2D로 난다. 새 `GiantAttack`은 3D(큰 거리)로 할지 지금처럼 맵 전체 2D로 할지 정해야 한다(Q3).
- **던지는 소리는 다른 도구의 기본값이기도 하다.** `ToolUser.UseSound`에서 따로 지정하지 않은 도구(해체 도구·헬리콥터 모자·패러글라이더)는 기본값 `BalloonThrow`를 받는다. 하지만 `ToolUser.Use`는 `UsedByClick` 도구에서만 불리므로, 실제로 던지는 소리가 나는지는 아이템 에셋의 `UsedByClick` 값을 보고 확인한다(P1에서). 헬리콥터 모자가 걸리면 `UseSound`에 따로 지정해 던지는 소리가 나지 않게 한다.
- 발소리는 둘 다 0.5초마다 재생된다(`MonsterAudio.WalkStepInterval`, `GiantPresenter.StepInterval`). 그래서 잘라 낸 한 걸음이 0.5초보다 길면 다음 걸음과 겹친다. 각 걸음은 끝을 페이드해 약 0.5~0.6초로 자른다.

---

## 3. 음원 가공(작업 환경에서 ffmpeg, 원본은 그대로 둔다)

공통 처리:
1. 모노(L+R 평균)로 바꾸고, 44.1 kHz 16-bit WAV로 만든다.
2. 앞 무음은 −45 dB 기준으로 자르고, 자른 시작 앞에 5 ms를 남긴다.
3. 뒤 무음을 자르고, 끝 30~80 ms는 페이드한다.
4. 피크를 −3 dBFS로 맞춘다. 헬리콥터 모자와 HOB 대포처럼 작은 파일은 올리고, 나머지는 줄인다.

| 출력 파일(= ID) | 원본 | 자르기 | 길이(예상) | 폴더 |
|---|---|---|---:|---|
| `GiantStep_1~3.wav` | 마녀가 소환한 괴물 발소리 | 0.15–0.85 / 1.20–1.90 / 2.25–2.95 s | 약 0.7 s ×3 | `SFX/Character` |
| `GiantAttack.wav` | 괴물이 공격하는 소리 + 쿵 | Q1 결정에 따라 | Q1 | `SFX/Escape` |
| `StunFire.wav` | 스턴건 | 0.00–0.38 s | 0.38 s | `SFX/Tool` |
| `SkyCannonFire.wav` | HOB 대포 | 0.00–2.55 s, 피크 −3 dB로 올림 | 2.55 s | `SFX/Escape` |
| `ColaCannonFire.wav` | 콜라 대포 | 0.00–1.85 s | 1.85 s | `SFX/Escape` |
| `HeliHatRotor.wav` | 헬리콥터 모자 | 3.0 s 전체, 끝 0.3 s와 처음을 교차 페이드해 이음매 없는 반복으로, 피크 −3 dB | 약 2.7 s | `SFX/Escape` |
| `GumBurst.wav` | 껌 수류탄 | 0.00–2.35 s | 2.35 s | `SFX/Tool` |
| `BalloonThrow.wav` | 던지는 소리 | 0.33–1.25 s | 0.92 s | `SFX/Tool` |
| `BalloonSplash.wav` | 물풍선 터짐 | 0.08–1.10 s | 1.0 s | `SFX/Tool` |
| `FlashBang.wav` | 섬광탄 | 0.00–1.45 s | 1.45 s | `SFX/Tool` |
| `MonsterStep_1·_2.wav` | 술래 발소리 | 0.60–1.20 / 1.75–2.35 s | 약 0.6 s ×2 | `SFX/Character` |
| `MonsterDash.wav` | 술래 촉수 돌진 | 0.05–1.05 s | 1.0 s | `SFX/Character` |
| `MonsterGrab.wav`(+`MonsterSquash.wav`) | 술래 공격 | Q2 결정에 따라 | Q2 | `SFX/Character` |

- 바뀌는 기존 파일은 지우지 않고 `_CleanupBackup/2026-11-23/Assets/10. Audio/SFX/…`로 옮긴다(.meta 포함, 되돌릴 수 있음). 대상: `StunFire`, `BalloonThrow`, `BalloonSplash`, `FlashBang`, `MonsterStep_1~3`, `MonsterDash`, `MonsterGrab`, 그리고 Q2에 따라 `MonsterSquash`.
- 가공한 WAV마다 길이·피크·앞 무음을 다시 재서 결과에 기록한다.

---

## 4. 코드 변경

### 4.1 `Audio/SoundId.cs` — 새 ID 6개(구간 끝에 덧붙임, 기존 번호를 바꾸지 않는다)
```csharp
    Cough = 219,
    GiantStep = 220,     // 거대 괴물 발걸음(술래 MonsterStep과 분리 — Request1009Plan.md §94)
    GiantAttack = 221,   // 거대 괴물 밟기: 공격 소리 + 끝의 쿵(§94)
    ...
    GliderOpen = 521,
    HeliHatRotor = 522,  // 헬리콥터 모자 비행 중 프로펠러(반복, 3D — §94)
    ColaCannonFire = 523,// 콜라 대포 발사(섬광탄·물풍선 소리와 분리 — §94)
    SkyCannonFire = 524, // Heaven Of Bakery 하늘 대포 발사(§94)
    ...
    GumStick = 613,
    GumBurst = 614,      // 껌 수류탄 터짐(슬라임 캐릭터의 GumSplat과 분리 — §94)
```
(§94는 이 작업을 `Request1009Plan.md`에 기록할 때의 번호다. 다른 번호로 기록하면 그에 맞춘다.)

### 4.2 재생 위치 바꾸기
```csharp
// Escape/Giant/GiantPresenter.cs:155  Footsteps
            GameAudio.PlayAt(SoundId.GiantStep, root.position);
// Escape/Giant/GiantPresenter.cs:173  StompImpact — Q1 결정에 따라 재생 시점이 바뀔 수 있다
        GameAudio.PlayAt(SoundId.GiantAttack, state.StompCenter);

// Escape/ColaCannonView.cs:138-139  Fire
        GameAudio.PlayAt(SoundId.ColaCannonFire, mouth);   // 두 줄(FlashBang + BalloonSplash) → 한 줄
// Escape/SkyCannonView.cs:175-176  Fire
        GameAudio.PlayAt(SoundId.SkyCannonFire, mouth);

// Escape/ToolHitReceiver.cs:117  껌 수류탄
            GameAudio.PlayAt(SoundId.GumBurst, point);
```

### 4.3 헬리콥터 모자 반복음 — `Escape/HatFlight.cs`
비행 상태는 모든 화면에서 같이 바뀐다(`EscapeState.Flights`). 그래서 비행이 시작될 때 모자 쓴 사람의 몸을 따라가는 3D 반복음을 켜고, 끝나면 끈다. 기존 반복음 사용 방식(`ToolUser.aimHum`)과 같다.
```csharp
    private AudioHandle rotor;

    // Update의 상태 변화 블록 안
        if (nowFlying != flying)
        {
            flying = nowFlying;
            SetHat(flying);
            if (flying) { startY = transform.position.y; cruiseDirection = Vector3.zero; rotor = GameAudio.StartLoop(SoundId.HeliHatRotor, transform); }
            else { rotor.Stop(); rotor = default; }
            if (cookie.IsMine) SetPhysics(!flying);
        }

    private void OnDestroy() { rotor.Stop(); }
```
- 내 캐릭터도 3D로 낸다. 몸을 따라가는 소리라 듣는 위치와 같은 자리에서 나서 사실상 가운데에서 들린다. 기존 `PlayCharacter`의 "내 것 2D" 규칙에 맞추려면 `transform` 대신 `null`(2D)을 넘긴다(Q5에서 함께 정함).

### 4.4 카탈로그(`Assets/Resources/Audio/SoundCatalog.asset`)
`Tools/TagOfChaos/Audio/Build Catalogs`를 실행하면 새 ID 항목이 생기고 파일이 연결된다. 기존 항목의 조정값(음량·거리)은 그대로 남는다. 새 항목의 시작값은 아래와 같이 정하고, 에디터 기본값(`SoundDefaults.Create`)에도 같은 규칙을 넣는다.

| ID | 공간 | 거리(min–max) | 감쇠 | 동시 | 중요도 | 메모 |
|---|---|---|---|---:|---|---|
| `GiantStep` | 3D | 6–80 m | Heavy | 4 | High | 거인이라 술래 발소리(30 m)보다 멀리 |
| `GiantAttack` | Q3 | Q3 | Heavy | 2 | Critical | 지금 밟기는 맵 전체 2D |
| `HeliHatRotor` | 3D | 2–30 m | Action | 4 | Normal | 반복 |
| `ColaCannonFire` | 3D | 3–40 m | Heavy | 2 | High | 지금 `FlashBang`(35 m)과 비슷하게 |
| `SkyCannonFire` | 3D | 3–45 m | Heavy | 2 | High | |
| `GumBurst` | 3D | 2–22 m | Action | 4 | Normal | 지금 `GumSplat`과 같게 |

### 4.5 시험
- 기존 `AudioTests.AllIds_HaveClips`: 새 ID 6개도 클립이 있어야 통과한다.
- 새 시험(같은 파일에): 새 ID마다 카탈로그 항목이 있고 공간·거리 값이 위 표와 같은지, 대포 2곳·거인 2곳·껌·헬리콥터 모자가 새 ID를 쓰는지(소스 검사).

---

## 5. 단계

| 단계 | 내용 | 확인 | 상태 |
|---|---|---|---|
| P0 | 결정(6장) 받기 · 대상 소스가 이 계획과 같은지 · 아이템 `UsedByClick` 확인(2.1) | — | ✅ |
| P1 | 음원 가공(3장) — WAV 13~16개, 길이·피크·앞 무음 재기 | 측정값 기록 | ✅ |
| P2 | 기존 파일 백업으로 옮기기 + 새 WAV 넣기 + 임포트 설정 확인(모노·Vorbis·DecompressOnLoad 자동) | 임포트 오류 0 | ✅ |
| P3 | `SoundId` 새 ID 6개 + 재생 위치 변경(4.1~4.3) + `SoundDefaults` | 컴파일 오류 0 | ✅ |
| P4 | `Build Catalogs` 실행 → 새 항목 값 설정(4.4) | `AudioTests` 통과 | ✅ |
| P5 | Play Mode(오프라인): 13가지 상황마다 실제로 재생되는 ID와 클립을 확인(재생 기록) | Console 0 | ✅ (대포 2곳·거인 공격은 소스 시험으로 확인) |
| P6 | 사용자 듣기 확인 → 음량·거리 조정은 카탈로그에서만 | 사용자 | 🔄 거인 발소리 네 발로 다시 만듦(7.3), 듣기 확인 대기 |
| P7 | 문서: `SoundReplacementList.md`·`SoundPlan.md`에 새 ID와 교체 기록 | — | ✅ |

P5에서 할 수 있는 것은 "어떤 소리가 어떤 상황에서 재생되는지"까지다. 소리가 귀에 어떻게 들리는지(크기·겹침·잘 맞는지)는 직접 들어 봐 주셔야 한다(P6).

---

## 6. 결정이 필요한 질문

| # | 질문 | 선택지 | 권장 |
|---|---|---|---|
| **Q1** | 거대 괴물 공격 소리 + 끝의 '쿵'을 언제 재생할까? 밟기 동작은 0.9초이고 발이 닿는 순간은 시작 후 0.4초다. 공격 소리는 2.5초 길이다. 밟기는 1.2초마다 다시 올 수 있다. | ① 요청 그대로(2.5초 공격 소리 + 끝에 쿵)를 밟기 시작에 재생 — 쿵이 실제 착지보다 약 2.3초 늦고, 연속 밟기에서 겹친다. ② 쿵이 착지(0.4초)에 오도록 공격 소리 앞 0.4초만 쓰고 바로 쿵 — 시각은 맞지만 공격 소리 대부분이 빠진다. ③ 공격 소리 + 끝에 쿵 파일을 만들되, 거대 괴물이 대상을 쫓기 시작하거나 밟기 직전 몸을 들 때 미리 재생해 쿵이 착지에 가깝게 오게 한다 — 대신 밟을지 미리 알 수 없어 헛소리가 날 수 있다. | ② 또는 ①(겹침을 막으려 동시 재생 1개 제한) — 직접 정해 주세요 |
| **Q2** | 술래 공격 소리(6초 = 긴 소리 0.3~3.4초 + 찍는 소리 4.05~5.15초)를 잡기 동작(2.63초, 누르는 순간 1.53초)에 어떻게 맞출까? | ① 앞 덩어리를 1.5초로 잘라 `MonsterGrab`(잡기 시작), 뒤 '찍는' 덩어리를 `MonsterSquash`(누르는 순간)로 — 동작과 맞는다. ② 6초 통째로 `MonsterGrab` — 쿠키가 사라진 뒤에도 3초 넘게 소리가 남는다. `MonsterSquash`는 그대로. | ① |
| **Q3** | 거대 괴물 공격(쿵)은 지금처럼 맵 전체 2D로 들리게 할까, 3D(거리에 따라 작아짐)로 할까? 쿵에 쓸 소리는 지금 쓰는 마녀 발소리(`WitchStep_1`)를 붙일까, 다른 소리를 주실까? | 2D / 3D(8–120 m), 쿵 = `WitchStep_1` / 새 소리 | 3D 8–120 m, 쿵 = `WitchStep_1` |
| **Q4** | 슬라임 캐릭터가 떨어질 때 '철퍽'(`GumSplat`)도 새 껌 수류탄 소리로 바꿀까? | 바꾸지 않음(분리) / 같이 바꿈 | 바꾸지 않음 |
| **Q5** | 물풍선 터짐 소리를 "물방울에 갇히는 순간"(`StunReceiver.cs:49`)과 "갇힌 물방울이 터질 때"(`WaterBubbleView.cs:108`)에도 쓸까? 헬리콥터 모자 소리는 쓴 사람 본인에게 2D, 다른 사람에게 3D로 할까? | 세 곳 모두 / 맞은 곳만. 본인 2D·남 3D / 모두 3D | 세 곳 모두(지금과 같음), 본인 2D·남 3D(다른 캐릭터 소리와 같은 규칙) |

---

## 7. 결과 (2026-11-23)

### 7.1 바뀐 것

| 상황 | 소리 ID | 파일(`Assets/10. Audio/SFX/`) | 공간 |
|---|---|---|---|
| 거대 괴물 발소리 | `GiantStep` **새** | `Character/GiantStep_1~3` (0.72초, 네 발 — 7.3) | 3D Heavy 6–80 m |
| 거대 괴물 내려찍기 | `GiantAttack` **새** | `Escape/GiantAttack` — 7.4의 받은 소리(3.34초). 첫 판(공격 소리 0.4초 + 합성 쿵 A)은 `_CleanupBackup/2026-11-23-v3/` | 3D Heavy 8–120 m |
| 헬리콥터 모자 | `HeliHatRotor` **새** | `Escape/HeliHatRotor` (교차 페이드 반복, 피크 −9 dB) | 본인 2D · 남 3D Action 2–30 m |
| 콜라 대포 | `ColaCannonFire` **새** | `Escape/ColaCannonFire` | 3D Heavy 3–40 m |
| 하늘 대포(HOB) | `SkyCannonFire` **새** | `Escape/SkyCannonFire` (피크 −3 dB) | 3D Heavy 3–45 m |
| 껌 수류탄 | `GumBurst` **새** | `Tool/GumBurst` (슬라임 `GumSplat`은 그대로) | 3D Action 2–22 m |
| 스턴건 | `StunFire` | 같은 이름에 덮어씀 | 그대로 |
| 던지기 | `BalloonThrow` | 덮어씀 | 그대로 |
| 물풍선 터짐(맞음·갇힘·물방울 터짐 3곳) | `BalloonSplash` | 덮어씀 | 그대로 |
| 섬광탄 | `FlashBang` | 덮어씀 | 그대로 |
| 술래 발소리 | `MonsterStep` | `_1`·`_2` 덮어씀, `_3`은 백업으로 | 그대로 |
| 술래 촉수 돌진 | `MonsterDash` | 덮어씀 | 그대로 |
| 술래 공격 | `MonsterGrab` + `MonsterSquash` | 앞 덩어리 1.5초 / 찍는 덩어리 | 그대로 |

- 코드: `SoundId.cs`(220·221·522·523·524·614), `GiantPresenter.Footsteps`·`StompImpact`, `ColaCannonView.Fire`·`SkyCannonView.Fire`(두 소리 → 한 소리), `ToolHitReceiver`(껌 → `GumBurst`), `HatFlight`(비행 중 반복 시작·끝, `OnDestroy`에서 멈춤), `AudioCatalogBuilder.SoundDefaults`·`Spatial`.
- 원래 파일: `_CleanupBackup/2026-11-23/Assets/10. Audio/SFX/…`(.meta 포함). 같은 이름 파일은 덮어써 GUID가 그대로다.
- 시험: `Assets/Editor/Tests/SfxReplace1123Tests.cs` + `AudioTests` 55/55 통과.

### 7.2 Play Mode 확인

- `GumBurst`·`BalloonSplash`·`FlashBang` 3D 재생, `HeliHatRotor` 비행 중 2D 반복·끝나면 멈춤, `StunFire` 0.38초, `BalloonThrow` 0.92초, `GiantStep` 변형 1·2·3 무작위 재생(0.72초). Console 오류·경고 0.
- 직접 보지 못한 것: 실제 밟기 경로의 `GiantAttack`, 콜라·하늘 대포 발사 — 소스 시험(`SharedSounds_AreSplit`)으로 새 ID 사용을 확인.

### 7.3 거대 괴물 발소리 — 발마다 소리(네 발)

- 사용자 의견: "두 발로 걸어오는 소리가 들린다." 원인: `GiantPresenter`가 Walk 동작 시간 0.5초마다 소리를 하나만 냈다. 그런데 Walk 동작(5.97초)에서는 네 발이 각자 0.5초마다 FR → BR → FL → BL 순서로 고르게 닿는다(동작을 직접 샘플해 잼). 즉 네 걸음에 한 번만 소리가 났다.
- 1차 조치(겹발 "다닥" 클립)도 두 발처럼 들려서 되돌렸다(`_CleanupBackup/2026-11-23-v2/`).
- **2차 조치(사용자 제안): 발 하나하나에 소리.**
  - `GiantPresenter.StepFeet`(LateUpdate, 동작이 발 위치를 정한 뒤)는 발 뼈 `Foot_FL·FR·BL·BR`의 높이(모델 기준)를 잰다. 높이가 0.13 위로 올라갔다가 0.09 아래로 내려오면 한 걸음으로 보고, 그 발 위치에서 `GiantStep`을 3D로 낸다.
  - 앞발만 화면을 흔든다. 밟기·가라앉기 중에는 발소리를 내지 않는다.
  - 클립은 한 걸음짜리(0.62초) 3개로 되돌렸다. 동시 재생은 4개에서 6개로 늘렸다.
- Play Mode 기록(실제로 걸어옴, 속도 3→4 m/s): `FR 0.00 · BR 0.28 · FL 0.53 · BL 0.79 · FR 1.06 …`. 걸음 간격은 속도 3에서 약 0.26초, 속도 4에서 약 0.2초. 기록 중 두 번 1초씩 끊긴 것은 확인 명령이 에디터를 잠깐 멈춘 때와 겹친다. Console 오류·경고 0, 시험 55/55.

### 7.4 거대 괴물 내려찍기 소리 교체

- 사용자가 준 MP3(6.02초, 48 kHz 스테레오, 피크 +0.4 dB로 잘림 165샘플)로 `GiantAttack`을 바꿨다.
- 이 소리는 발이 닿는 순간(`StompImpact`, 밟기 시작 0.4초)에 재생된다. 그래서 타격이 0.09초에 시작하는 원본의 앞을 0.06초에서 잘랐다. 끝은 3.4초에서 잘랐다(그 뒤는 잡음뿐). 2.8초부터 줄이고, 모노 44.1 kHz, 피크 −3 dB로 맞췄다. 결과는 3.34초다.
- 같은 이름에 덮어써 GUID와 카탈로그 연결은 그대로다. Play Mode에서 실제 `StompImpact` 경로로 3D 재생을 확인했고, Console 오류·경고 0, 시험 55/55.
- 밟기는 1.2초마다 다시 올 수 있어서 소리가 겹칠 수 있다. 동시 재생은 2개이고, 넘치면 가장 오래된 것(꼬리 부분)이 끊긴다.

