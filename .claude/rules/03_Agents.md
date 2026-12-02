# 담당자(하위 에이전트) 배분 규칙

> 담당자 수와 경계의 근거, 경계를 코드로 지키는 구조 정리(요청별 처리기·도구 전략 등)와 그 단계는 **`Plan.md/AgentPlan.md`**에 있다. 담당자를 더하거나 빼거나, 탈출 모드 구조를 고치는 작업 전에 먼저 읽는다.

TagOfChaos는 영역마다 담당자를 둔다. 담당자 정의는 `.claude/agents/*.md`에 있고, 이 저장소로 여는 모든 세션이 같은 담당자와 이 규칙을 쓴다.
메인 세션(사용자와 대화하는 Claude)이 일을 나누고, 담당자의 결과를 모아 사용자에게 한국어로 보고한다.

## 담당자

**파일 하나하나의 주인은 `.claude/agents/OWNERS`가 정한다**(위에서부터 처음 맞는 규칙). 바뀐 파일의 담당자는 이렇게 고른다.
```bash
git diff --name-only <작업 전 커밋>..HEAD | python3 tools/owners.py -
python3 tools/owners.py --report   # 주인 없는 파일(UNOWNED)·담당자별 양 점검 — 새 폴더를 만들면 OWNERS에 규칙을 더한다
```

| 담당자 | 맡는 곳(요약 — 정확한 배정은 OWNERS) | 주로 보는 것 |
|---|---|---|
| `net-specialist` | `Net/`, `Core/`의 네트워크 어댑터(`Net*`·`Room*`·`Authority*`·음성 등), `Lobby/`의 접속·지역·권한, `Dev/`, `Editor/Net`·`Editor/Dev` | 방장 권위, Photon ↔ Steam 스위치, `Claude.md` 네트워크 규칙 7가지 |
| `escape-core` | 탈출 모드 **판 흐름**: `EscapeAuthority`·`EscapeState`·`EscapeManager`·`EscapeNet`, 상자·건물 수리·로켓·탈출구·무지개 상자·스파이, 마녀 연출, 역할 카드, `Hell/`, 공용 HUD, `Editor/Escape` — 규칙·화면 함께 | 요청 검증, 상태 형식(`FormatVersion`), 방장 교체 이어받기, 판 연출 |
| `escape-items` | 탈출 모드 **아이템 기능**: 인벤토리·들기, 도구·효과, 투척(`Projectile/`), 함정, 탈것, 괴물 스킬, 녹음기, AI(`DecoyAI/`) — 규칙·화면·효과 함께 | 아이템별 판정·궤적·효과, AI 경로 |
| `monster-specialist` | `Monster/`, `Escape/Giant/`, `Editor/Giant`·`Editor/Monster` | 잡기·돌진 판정, 괴물 배정, 거대 괴물·파괴 |
| `player-specialist` | `Unit/`, `Camera/`, `Interaction/`, `GameManager/`, `Core/`의 입력·설정·캐릭터 공용, `Editor/Characters`·`Cookie`·`Animation`·`Interaction` | 쿠키 조작·애니메이션·들기, 카메라, 상호작용, 스폰·ESC |
| `ui-audio-specialist` | `UI/`, `Lobby/`의 화면 코드, `Audio/`, `Cinematic/`, `Editor/UI`·`Audio`·`Cinematic`·`Lobby` | UI 스킨·HUD·로비 화면, 소리·음악 |
| `map-specialist` | 맵 씬, `Editor/Maps`·`Gingerbread`·`WitchCookieHouse`·`Cauldron`·`Lighting`, `Environment/`, 맵 구조물(`Escape/Map/`·`MonsterRoom*`·`MonsterElevator*` 등), `Assets/Maps`·`09. Environment` | 맵 빌더·NavMesh·통과성 검사, 문·놀이기구, 씬·프리팹(에디터 작업 — 한 번에 한 명) |
| `unity-verifier` | Unity MCP(사용자 PC의 에디터) | **실패 분석 전용**: `verify.py` 결과에 실패가 많거나 원인이 불분명할 때만 부른다. 검증 실행 자체는 메인 세션이 한다(아래 "검증"). 코드는 고치지 않는다 |

- 시험 파일(`Editor/Tests/`, OWNERS의 `tests`)은 그 시험이 다루는 코드의 담당자가 맡는다.
- **`EscapeAuthority`·`EscapeState`·`EscapeNet`·`EscapeManager`는 `escape-core`만 고친다.** `escape-items`의 기능에 새 요청 판정·상태 칸이 필요하면 `escape-core`가 먼저 그 부분을 넣고, 그 뒤 `escape-items`가 아이템 쪽을 고친다(같은 파일 동시 수정 충돌 방지). 근본 해결은 12차 X-03.
- 두 담당자 범위에 걸친 일은 주된 쪽이 맡고, 다른 쪽 파일을 바꿔야 하면 멈추고 메인 세션에 알린다.
- 3D 모델·애니메이션(Blender MCP) 담당은 Blender MCP를 다시 쓸 때 더한다.

## 모델과 사용량 줄이기(가벼운 방식, 2026-12-01 사용자 결정)

| 역할 | 모델 | 어떻게 |
|---|---|---|
| 구현(수정 모드) | Opus — 담당자 정의 `model: opus` | 정의 그대로 띄운다 |
| 리뷰(리뷰 모드) | **Sonnet** | 담당자 정의로 띄우되 Agent 호출에 **`model: "sonnet"`**을 넘긴다(정의의 opus를 덮어씀) |
| 검증 실행 | (LLM 없음) | 메인 세션이 `tools/verify.py`를 Bash 백그라운드로 직접 돌리고 결과 표(`verify.md`)만 읽는다 |
| 실패 분석 `unity-verifier` | Sonnet — 정의 `model: sonnet` | 실패가 많거나 원인이 불분명할 때만 |

- **리뷰는 단계당 1명.** 바뀐 파일의 주된 영역 담당자 하나만(구현한 담당자는 제외 — 새 인스턴스). 영역이 둘 이상 걸쳐도 1명이 본다.
- **리뷰는 바뀐 부분(diff)만** 본다: 리뷰어에게 `git diff <작업 전 커밋>..HEAD -- <바뀐 파일>`과 승인된 계획 요지만 넘긴다. 원본 전체를 줄 단위로 대조하라고 하지 않는다.
- **작은 후속 수정은 리뷰를 생략**한다(리뷰 지적을 반영한 수정, 수십 줄 이하의 정리). 메인 세션이 diff를 직접 확인하고 보고에 "리뷰 생략(작은 후속)"이라고 적는다.
- **Play Mode는 남은 일의 끝에 한 번.** 단계마다는 메인 세션이 직접 돌리는 `verify.py`(컴파일·Console·EditMode 전체)만 한다. 단, 동작을 바꾸는 작업(기능 추가·버그 수정)은 그 작업 끝에 Play Mode를 한다.
- 담당자 보고는 짧게(20줄 안팎)로 요청한다.

## 지시 작성 규칙(읽는 양 줄이기, 2026-12-01 사용자 결정)

**언제 담당자를 쓰나**
- **작은 일**(한 영역, 파일 몇 개, 버그 하나·수치 조정): 메인 세션이 직접 고친다. 리뷰는 1명(Sonnet·diff)은 붙인다.
- **큰 일**(여러 영역, 동시에 할 수 있는 일, 큰 리팩터링): 담당자에게 나눈다.

**지시에 넣는 것**
1. 고칠 **파일·함수·줄 범위**와 필요한 **결정 요지 3~5줄**. "계획 문서 전체를 읽어라" 같은 넓은 지시는 하지 않는다(정의 파일·`Claude.md`·규칙은 자동으로 읽힌다).
2. 고정 문구: "동작 변화 0(지시가 없으면) · 네트워크 형식 불변 · Photon 타입 금지(`Net.*`만) · 코드 한글 금지 · 범위 밖을 고쳐야 하면 멈추고 보고 · 바꾸는 시그니처·동작의 호출처는 grep으로 전부 확인".
3. 연결된 코드는 전체를 읽지 말고 **시그니처·호출처만 grep**으로.
4. 메인 세션은 범위를 짚기 전에 grep으로 먼저 확인한다(범위를 잘못 짚지 않게).

**이어 맡기기**
- 리뷰 반영 같은 후속 수정은 새 담당자 대신 **방금 구현한 담당자에게 `SendMessage`로 이어 보낸다**(이미 읽은 내용을 기억). 그 사이 같은 파일이 바뀌었으면 "바뀐 파일: …, 다시 읽고 고쳐라"를 알린다. 오래 지난 일이면 새 담당자를 쓴다.

**리뷰**
- diff만 보되, 큰 단계 끝에는 변경이 닿는 흐름(방장 판정·방장 교체·늦게 들어온 사람·화면 연출)을 짚어 준다.

**대화 길이**
- 메인 세션은 큰 파일 읽기·큰 수정을 담당자에게 맡긴다. 대화가 길어지면 진행 상황을 계획 문서에 적고 새 세션으로 넘긴다.

**남는 위험과 그물**: 좁은 범위로 놓친 연결은 컴파일·Console·EditMode 전체(약 890개)·지킴 시험·PR 검사·리뷰 1명·끝의 Play Mode가 잡는다. 시험이 없는 동작(멀티·방장 교체·연출)은 Play Mode와 두 대 시험이 맡는다.

## 검증(메인 세션이 직접, 2026-12-02 사용자 결정 — `AgentPlan.md` 11장)

- 메인 세션이 `python3 tools/verify.py …`를 **Bash 백그라운드**로 돌리고, 끝나면 결과 표(`--out`으로 쓴 `verify.md`)와 종료 코드만 읽는다. 검증에 LLM 담당자를 띄우지 않는다.
- 담당자(리뷰·수정)는 Unity 시험을 돌리지 않는다. 관련 시험 클래스 목록만 보고에 적고, 메인 세션이 목록을 합쳐 `--tests A,B,C`로 **한 번** 돌린다.
- **검증하는 동안 금지**: (1) PC 받아오기가 끝날 때까지(로그 `sync: 받아옴`) 푸시하지 않는다 — PC가 다른 커밋을 받아 결과가 참고용이 된다. (2) 검증이 끝날 때까지 에디터를 바꾸는 MCP 호출(`execute_code` 쓰기·Play Mode·씬 저장)을 하지 않는다.
- 실패가 많거나 원인이 불분명하면 그때 `unity-verifier`(Sonnet)에게 결과 파일 경로를 주고 분석만 맡긴다.
- 사용량 한도로 담당자를 못 띄울 때도 검증·Play Mode는 메인 세션이 스크립트(`verify.py`·`tools/mcp.py`)로 계속할 수 있다.

## 동시에 해도 되는 일과 안 되는 일

| 일 | 동시 실행 | 방법 |
|---|---|---|
| 리뷰·조사(읽기만) | ✅ 여러 담당자 동시 | 담당자에게 "리뷰 모드"로 맡긴다. 파일을 바꾸지 않는다 |
| 코드 수정(저장소 파일) | ⚠️ 따로 작업 공간일 때만 | 담당자를 `isolation: "worktree"`로 띄운다. 작업 공간 없이 고치는 일은 **한 번에 한 담당자만** |
| Unity 에디터 변경(MCP로 씬·프리팹·에셋·`execute_code` 쓰기) | ❌ 한 번에 한 명 | 에디터는 사용자 PC의 프로젝트 하나라 작업 공간으로 나눌 수 없다 |
| Unity 검증(`tools/verify.py`) | ❌ 한 번에 하나 | **메인 세션만** 돌린다(담당자는 시험을 돌리지 않고 관련 시험 클래스 목록만 돌려준다). 다른 담당자가 MCP로 에디터를 바꾸는 동안에는 돌리지 않는다 |
| Unity MCP 읽기(`read_console`·`manage_scene get_*` 등) | ✅ | 바꾸지 않는 호출만 |

## 일 나누는 절차(메인 세션)

1. 요청을 영역별로 나눈다. 리뷰·조사는 해당 담당자들을 한 번에 띄운다.
2. 수정이 필요하면 `Claude.md`대로 **계획을 먼저 사용자에게 보여 주고 승인**을 받는다. 담당자는 승인된 계획만 수행한다.
3. 수정 담당자가 둘 이상이면 각자 worktree로 띄운다. 하나뿐이면 worktree 없이 써도 되지만 그동안 다른 담당자에게 수정을 맡기지 않는다.
4. 담당자는 자기 작업 공간에서 커밋까지만 한다. 메인 세션이 결과를 작업 브랜치로 합치고(충돌은 메인 세션이 해결) 푸시한다.
5. 합친 결과를 **먼저 커밋·푸시**한 뒤 메인 세션이 검증한다(아래 "검증"). 검증 대상은 **사용자 PC의 Unity 프로젝트**이므로 `verify.py --sync-branch <브랜치> --expect-sha <푸시한 커밋>`으로 PC를 받아오게 한다. 받아오지 못했으면(종료 코드 4) 결과는 참고용이고 보고에 그렇게 적는다.
6. PR은 `02_GitWorkflow.md`대로 메인 세션이 만들고, 아래 "코드 리뷰 절차"대로 **새 리뷰어**가 리뷰한다.

## 코드 리뷰 절차(메인 세션)

**리뷰는 구현과 떨어진 눈으로 한다.** 구현을 맡았던 담당자 인스턴스는 자기 코드를 리뷰하지 않는다.

1. 리뷰할 범위(PR 번호, 폴더, 커밋 범위)를 정한다. 구현 작업 뒤라면 그 작업의 커밋 범위(`<작업 전 커밋>..HEAD`)만 본다. PR #1처럼 바뀐 파일이 수천 개면 `.cs` 스크립트나 커밋 범위로 좁힌다.
2. 주된 영역의 담당자 정의로 **새 리뷰어 1명**을 띄운다(구현 때의 대화·맥락을 넘기지 않는다, `model: "sonnet"`, 바뀐 부분만 — 위 "모델과 사용량 줄이기").
   - 리뷰어에게 넘기는 것: 범위(커밋), 바뀐 파일 목록, 승인된 계획의 요지. 구현 담당자의 설명·변명은 넘기지 않는다.
3. 리뷰어 결과를 모아 겹치는 것을 합치고, 심각한 순서로 정리한다.
4. 결과를 **GitHub PR 리뷰 하나로** 올린다(리뷰 본문 + 줄별 댓글).
   ```bash
   gh api repos/Zoselro/3DTagOfChaos/pulls/<번호>/reviews --input <리뷰 JSON 파일>
   ```
   - JSON: `{"event": "COMMENT", "body": "<요약>", "comments": [{"path": "<파일>", "line": <줄>, "side": "RIGHT", "body": "<내용>"}]}`
   - 본문 맨 앞 줄에 `<!-- claude-review sha=<리뷰한 마지막 커밋> -->`를 넣는다(`@claude review`가 다음에 그 뒤부터 본다).
   - 본문 끝에 `_Generated by [Claude Code](https://claude.ai/code)_` 꼬리말을 붙인다.
   - 리뷰가 올라가면 `.github/workflows/review-mail.yml`이 사용자 이메일로 보낸다(저장소 Secrets 필요 — `02_GitWorkflow.md`).
5. 승인(`APPROVE`)·병합은 하지 않는다. 리뷰는 `COMMENT`로만 올린다.

## 구현 요청 전체 흐름

계획 승인(사용자) → 담당자 구현(따로 작업 공간 또는 한 번에 한 명) → 메인 세션이 합쳐 커밋·푸시 → 메인 세션이 `verify.py`로 PC를 받아오고 검증 → PR(검증이 0이 아니면 Draft) → 새 리뷰어들이 리뷰 → PR 리뷰로 올림 → 메일.
단계별 명령은 `02_GitWorkflow.md` "작업 완료 후 PR 생성"에 있다.

## GitHub에서 `@claude review`(`.github/workflows/claude-review.yml`)

PR 댓글에 `@claude review`(뒤에 범위·관점을 적어도 된다)를 쓰면 GitHub 서버에서 Claude가 돈다. 저장소 쓰기 권한이 있는 사람의 댓글만 받는다. 그 밖의 때(푸시 등)에는 돌지 않는다.

1. 범위: 이 PR의 마지막 Claude 리뷰(본문의 `<!-- claude-review sha=… -->`) 이후 바뀐 C# 파일. 처음이면 기준 브랜치와 갈라진 지점부터.
2. 담당자들이 리뷰 모드(Sonnet)로 **동시에** 리뷰하고, 각자 관련 시험 클래스 목록을 돌려준다(시험은 돌리지 않는다).
3. Unity MCP 터널(`.mcp.json`)로 사용자 PC의 Unity에 붙어, 메인 세션이 담당자들의 목록을 합쳐 `verify.py --sync-branch <PR 브랜치> --expect-sha <PR 커밋> --tests <합친 목록>`을 **한 번** 돌린다(아래 "PC 자동 받아오기").
4. 결과를 한국어 PR 리뷰 하나(`COMMENT`)로 올린다. 본문에 "담당자 | 고른 시험 클래스 | 결과(✅ 통과 / ❌ 실패한 시험 이름)" 표를 넣고 그 아래에 `verify.py` 결과 표를 붙인다. 같은 워크플로가 메일로 보내고, 같은 워크플로가 메일로 보낸다(`review-mail.yml`은 봇이 올린 이 리뷰를 건너뛰어 메일이 두 번 가지 않는다. 세션에서 사용자 계정으로 올린 리뷰는 `review-mail.yml`이 보낸다).

필요한 것: 저장소 Secret `CLAUDE_CODE_OAUTH_TOKEN`(PC에서 `claude setup-token`으로 만든 구독 토큰), 메일 Secrets(`02_GitWorkflow.md`). 시험까지 하려면 PC가 켜져 있고 Unity·MCP·터널이 떠 있으며 `.mcp.json` 주소가 지금 주소여야 한다. 아니면 리뷰만 올라가고 "Unity 시험 못 함"이 적힌다.

### PC 자동 받아오기(`tools/verify.py --sync-branch <브랜치> --expect-sha <커밋>`)
- PC 프로젝트가 **이미 그 브랜치에 있고**, 추적 파일에 **저장(커밋) 안 한 변경이 없을 때만** `git fetch` + `git merge --ff-only`로 받아온다. 그 뒤 Unity가 다시 컴파일할 때까지 기다린다.
- 예외(2026-12-02 사용자 결정): 에디터 작업(씬·프리팹·메시)으로 PC의 추적 파일이 바뀐 경우, 메인 세션이 그 파일을 MCP로 **바이트 그대로** 가져와 커밋·푸시한다. 그 뒤 받아오기는 PC의 바뀐 파일이 **모두** 받을 커밋과 바이트가 같을 때만 그 파일을 인덱스에 올리고 빨리 감는다. 하나라도 다르면 받지 않는다(덮어쓰기·자료 손실 없음).
- 브랜치 바꾸기·`stash`·`reset`·강제 덮어쓰기는 **절대 하지 않는다**.
- 조건이 안 맞으면 받지 않고 시험만 돌리며, 결과에 "참고용 결과 — 이유 · PC 커밋 · PR 커밋"을 적는다(종료 코드 4).

## 한국어 강제(훅, `.claude/settings.json`)

- `PreToolUse`(`.claude/hooks/korean-review.mjs`): GitHub에 리뷰·댓글을 올리는 `gh api …/reviews`·`…/comments`·`gh pr review|comment`, 그리고 `/code-review`의 결과 보고(`ReportFindings`)를 검사한다. 코드 블록·`백틱 식별자`·URL을 뺀 설명이 한국어가 아니면 막는다.
- `UserPromptSubmit`(`.claude/hooks/korean-context.mjs`): 사용자 메시지마다 한국어 규칙을 덧붙인다.
- 답변·담당자 보고를 LLM이 판정하던 `Stop`·`SubagentStop` 훅은 오탐 반복과 판정 비용 때문에 없앴다(2026-12-02, `AgentPlan.md` 11장). 담당자 보고의 한국어는 정의 파일의 규칙으로 지킨다.

## 담당자 보고 형식

- 한국어로 쓴다. 클래스·메서드·파일 이름 같은 식별자만 영어로 둔다.
- 리뷰: 발견마다 `파일:줄`, 심각도(High·Medium·Low), 무엇이 문제인지, 어떤 상황에서 터지는지, 권장 조치. 끝에 관련 시험 클래스 목록.
- 수정: 바꾼 파일, 커밋, 확인한 것과 확인하지 못한 것, 관련 시험 클래스 목록.
