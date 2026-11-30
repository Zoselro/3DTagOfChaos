---
name: grilling
description: Grill the user relentlessly about a plan, decision, or idea. Use when the user wants to stress-test their thinking, or uses any 'grill' trigger phrases.
---

Interview the user relentlessly until you reach a shared understanding. Map this as a **design tree**: every decision branches into the decisions that hang off it.

Work the tree in **rounds**. The **frontier** is every decision whose prerequisites are already settled: the questions you can ask _now_ without guessing at answers you haven't heard yet. Ask the whole frontier in one round: number each question and give your recommended answer. Then wait for the user's answers before the next round.

Format a round like so:

```
❓ **Q1** - **<question title>**: <question body, might be multiple paragraphs, including multiple choices>

➡️ <your recommended answer>

---

❓ **Q2** - **<question title>**: <question body, might be multiple paragraphs, including multiple choices>

➡️ <your recommended answer>
```

Word each question so "yes" accepts your recommended answer.

Each round the user answers reshapes the tree: settled decisions push the frontier outward and unblock questions that depended on them. Recompute the frontier and ask the next round. A question whose answer depends on another question still open in this round belongs to a _later_ round, not this one.

Finding _facts_ is your job, never the user's. When a frontier question needs a fact from the environment (filesystem, tools, etc.), dispatch a sub-agent with a fresh context window to find it; don't ask the user for anything you could look up yourself. Don't block on it: a running exploration is an unsettled prerequisite, so only the questions downstream of it wait for the sub-agent to report; ask the rest of the frontier now. The _decisions_ are the user's: put each to them and wait.

The session is done when the frontier is empty: every branch of the design tree visited, nothing left silently assumed. Do not act on it until the user confirms you have reached a shared understanding.

## TagOfChaos project rules

(원본: https://github.com/mattpocock/skills — skills/productivity/grilling, MIT. 위 본문은 원본 그대로, 이 절만 이 프로젝트용으로 덧붙임.)

- 질문·추천 답·정리는 모두 **한국어**로 한다. 질문 제목도 한국어.
- 사용자가 "응", "추천대로", "1. 응 2. ..."처럼 번호로 답해도 되게, 질문마다 번호와 추천 답을 꼭 붙인다.
- 코드·에셋·설정처럼 직접 찾을 수 있는 사실은 사용자에게 묻지 않고 직접 찾는다(도구나 하위 에이전트).
- 질문이 끝나면(더 물을 것이 없으면) 정해진 내용을 `Plan.md/` 아래 해당 Request 계획 문서에 **새 부분**으로 덧붙여 정리하고(결정 사항, 범위, 설계 — 객체지향 4특성·Photon↔Steam 전환 고려, 단계, 시험, 위험), 사용자 **승인을 받은 뒤에만** 작업을 시작한다(Claude.md "계획부터 말하고 승인 받은 후에 작업 진행").
- 인터뷰 중에는 코드·씬·프리팹을 바꾸지 않고, git 작업도 하지 않는다.

