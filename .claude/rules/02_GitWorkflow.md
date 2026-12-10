# GitHub Pull Request 자동화 규칙

PR 자동화는 세 층으로 이루어진다.

| 층 | 파일 | 하는 일 |
|---|---|---|
| 1. Unity 검증 | `tools/verify.py`, `tools/known_failures.txt` | 사용자 PC의 Unity 에디터에서 Unity MCP로 컴파일 → Console → EditMode 전체 시험 → PR 본문용 결과 표 |
| 2. PR 양식 | `.github/pull_request_template.md`, 이 문서 | PR 본문 6개 항목, 만들기·갱신 절차 |
| 3. GitHub Actions | `.github/workflows/pr-checks.yml`, `tools/pr_checks.py` | Unity 없이 가벼운 검사(`.meta` 짝·Photon 허용 목록·파일 크기·PR 본문 항목) |

Unity 컴파일과 시험은 Actions에서 돌리지 않는다(저장소가 수 GB이고 Unity 라이선스가 필요하다). 1층이 맡는다.

코드 리뷰는 담당자(하위 에이전트)들이 나눠 하고(`03_Agents.md`), 한국어 PR 리뷰로 올라가면 `.github/workflows/review-mail.yml`(`tools/send_review_mail.py`)이 사용자 이메일로 보낸다.
- 필요한 저장소 Secrets(GitHub → Settings → Secrets and variables → Actions): `MAIL_USERNAME`(보내는 메일 계정), `MAIL_APP_PASSWORD`(Gmail은 앱 비밀번호), 선택 `MAIL_TO`(받는 주소, 없으면 `MAIL_USERNAME`)·`MAIL_SMTP_HOST`·`MAIL_SMTP_PORT`(기본 Gmail 465).
- 이메일 주소·비밀번호는 저장소 파일에 쓰지 않는다. Secrets가 없으면 메일 단계는 건너뛴다.

사용자가 PR 댓글에 `@claude review`를 쓰면 GitHub에서도 담당자 리뷰(담당이 있는 모든 바뀐 파일 — C#·씬·SO·하네스·원본 아트) + PC Unity 시험 + 메일이 돈다(`.github/workflows/claude-review.yml`, 절차는 `03_Agents.md`). Secret `CLAUDE_CODE_OAUTH_TOKEN`이 필요하다.

## 작업 완료 후 PR 생성

구현 요청 하나는 **계획 승인 → 담당자 구현 → 커밋·푸시 → PC 받아오기 + Unity 검증 → PR → 새 리뷰어 리뷰 → 메일** 순서로 끝까지 간다.
계획 승인만 사용자에게 묻고, 그 뒤 단계는 사용자가 따로 말하지 않아도 매번 한다.

> 순서가 중요한 이유: Unity 검증은 **사용자 PC의 프로젝트**를 시험하고, PC는 GitHub에 올라간 커밋만 받아올 수 있다.
> 푸시 전에 검증하면 방금 고친 코드가 아니라 PC에 있던 예전 코드를 시험하게 된다.

1. 수정한 파일과 Git 변경사항을 확인한다(`git status`, `git diff --stat`). 이번 작업 시작 커밋(`<작업 전 커밋>`)을 기억해 둔다.
2. 불필요한 파일 및 임시 파일이 포함되지 않았는지 확인한다. 새 에셋은 `.meta`와 함께 올린다.
3. 작업 브랜치에 변경사항을 커밋하고 GitHub에 Push한다.
4. PC 프로젝트를 방금 푸시한 커밋으로 받아온 뒤 Unity 컴파일 및 EditMode 전체 시험을 수행한다(**메인 세션이 Bash 백그라운드로 직접** 돌리고 결과 표만 읽는다 — `03_Agents.md` "검증". 검증하는 동안은 PC 받아오기가 끝날 때까지 푸시하지 않고, 끝날 때까지 에디터를 바꾸는 MCP 호출을 하지 않는다).
   ```bash
   python3 tools/verify.py --sync-branch <작업 브랜치> --expect-sha $(git rev-parse HEAD) --out <스크래치 폴더>/verify.md
   ```
   - 종료 코드 0 = 통과, 1 = 컴파일 오류·Console 오류·새 시험 실패, 3 = Unity MCP 연결 안 됨, 시험이 끝나지 않음, 또는 시험이 돌지 않음(작업 실패 상태·총 0개, `--tests`로 고른 시험 0개 — 표에 ⚠️로 적힘), 4 = PC가 그 커밋이 아니어서 참고용 결과.
   - 3이면 `.claude/rules/01_Unity_Blender_MCP.md`대로 사용자에게 새 터널 주소를 받아 다시 돌린다. 끝내 못 돌리면 Draft PR로 만들고 "Unity 검증 못 함"을 본문에 적는다.
   - 4이면(PC가 다른 브랜치이거나 저장 안 한 변경이 있음) PC를 받아오지 않은 것이다. 이유를 사용자에게 알리고, 결과는 "참고용"으로 본문에 적고 Draft PR로 만든다.
   - 1이면 고칠 수 있는 오류는 담당자가 고쳐 3단계부터 다시 한다. 못 고치면 Draft PR로 만든다.
5. 가벼운 검사를 돌린다(Actions와 같은 검사).
   ```bash
   python3 tools/pr_checks.py --base origin/main --body-file <PR 본문 파일>
   ```
6. 시험 결과를 PR 본문에 정리한다. `verify.md`의 표를 "테스트 수행 결과"에 그대로 붙인다.
7. 아래 "PR 만들기·갱신"대로 PR을 만들거나 갱신한다. 4단계가 0이 아니면 Draft로 만든다.
8. **새 리뷰어가 코드 리뷰를 올린다(사용자가 따로 말하지 않아도 매번).**
   - 이번 작업에서 바뀐 파일(`git diff --name-only <작업 전 커밋>..HEAD`)의 담당자를 `python3 tools/owners.py -`(규칙 `.claude/agents/OWNERS`)로 고른다. 지시 문서(`.claude/rules`·`.claude/agents`·`Plan.md/` 등 주인이 `-`인 문서)만 바뀌었으면 이 단계를 건너뛰고 보고에 그렇게 적는다. 하네스(`tools/`·`.github/`·`.claude/hooks`)가 바뀌었으면 `harness-specialist`가 리뷰한다.
   - **구현한 담당자는 리뷰하지 않는다.** 주된 영역의 담당자 정의로 **새로** 띄운 리뷰어 **1명**(Sonnet, `03_Agents.md` "모델과 사용량 줄이기")이 이번 작업의 **바뀐 부분(diff)만** 본다. 작은 후속 수정은 리뷰를 생략한다. 리뷰어는 관련 시험 클래스 목록도 돌려준다 — 4단계에서 돌리지 않은 시험이면 메인 세션이 `verify.py --tests <목록>`으로 한 번 돌리고, 리뷰 본문에 "담당자 | 고른 시험 클래스 | 결과" 표로 적는다.
   - 결과를 모아 `03_Agents.md`의 "코드 리뷰 절차" 3번대로 **한국어 PR 리뷰 하나(`COMMENT`)**로 올린다. 리뷰 본문 맨 앞 줄에 `<!-- claude-review sha=<HEAD 커밋> -->`를 넣어 `@claude review`가 다음에 이어서 보게 한다. 리뷰가 올라가면 리뷰 메일 워크플로가 사용자 이메일로 보낸다.
   - 리뷰에서 High 문제가 나오면 고치지 말고 사용자에게 먼저 보고한다(고치는 것은 계획·승인 뒤).
9. 최종 보고(아래 "최종 보고")를 한다.

## PR 만들기·갱신

- 클라우드 세션에서는 `gh pr …` 명령이 막혀 있으므로 `gh api`를 쓴다(사용자 PC에서는 `gh pr`도 된다).
- 먼저 같은 브랜치에 열린 PR이 있는지 본다.
  ```bash
  gh api "repos/Zoselro/3DTagOfChaos/pulls?state=open&head=Zoselro:<브랜치>"
  ```
- 열린 PR이 없으면 만든다. 검증이 통과하지 않았으면 `-F draft=true`를 붙인다.
  ```bash
  gh api repos/Zoselro/3DTagOfChaos/pulls -f title="<제목>" -f head="<브랜치>" -f base=main -F body=@<본문 파일>
  ```
- 열린 PR이 있으면 새로 만들지 않고 본문(특히 시험 결과 표)만 갱신한다.
  ```bash
  gh api -X PATCH repos/Zoselro/3DTagOfChaos/pulls/<번호> -F body=@<본문 파일>
  ```

## PR 생성 규칙

- 기본 대상 브랜치는 main이다.
- main 브랜치에 직접 Push하지 않는다.
- 작업 브랜치에서 PR을 생성한다.
- 동일한 작업 브랜치에 이미 열린 PR이 있다면 중복 생성하지 않는다.
- PR 제목은 변경사항을 명확하게 표현한다.
- PR 본문은 `.github/pull_request_template.md`의 6개 항목을 모두 갖춘다(Actions `body` 검사가 확인한다).
  - 작업 목적
  - 주요 변경사항
  - 수정된 파일 및 시스템
  - 테스트 수행 결과
  - 테스트하지 못한 항목
  - 추가 확인이 필요한 사항

## 테스트 실패 시

- 테스트 실패를 숨기거나 성공으로 표시하지 않는다. `verify.py`는 실패를 세 가지로 나눠 모두 보여 준다.
  - **새 실패**: 이 변경 때문일 수 있다. 고치거나, 못 고치면 Draft PR로 만든다.
  - **기존 실패**: `tools/known_failures.txt`에 있는 것. 본문에는 그대로 남는다.
  - **환경 문제**: 에디터 설정 때문(예: 네트워크 방식이 `steam`인데 Steam이 꺼져 있음). 설정을 바로잡고 다시 돌린다.
- `known_failures.txt`에는 변경 전부터 실패했다는 근거(계획 문서, 이전 실행 기록)가 있을 때만 추가하고, 근거를 `#` 뒤에 적는다. 시험이 고쳐지면 그 줄을 지운다.
- 수정 가능한 오류는 수정하고 재검증한다.
- 해결하지 못한 문제가 있다면 Draft PR로 생성한다.
- 실패 원인과 남은 작업을 PR 본문에 명시한다.

## 금지 사항

- 사용자 승인 없이 PR을 병합하지 않는다.
- main 브랜치에 직접 Push하지 않는다.
- 테스트 결과를 임의로 조작하지 않는다. 실패를 통과시키려고 `known_failures.txt`에 넣지 않는다.
- 기존 PR을 확인하지 않고 중복 PR을 생성하지 않는다.

## 최종 보고

PR 생성이 완료되면 다음 정보를 사용자에게 보고한다.

- PR 번호
- PR 제목
- PR URL
- 변경사항 요약
- 테스트 결과
- 추가 확인 사항
