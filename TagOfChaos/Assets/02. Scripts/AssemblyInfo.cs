using System.Runtime.CompilerServices;

// 게임 코드 어셈블리(TagOfChaos.Scripts)의 internal을 여는 곳(AgentPlan.md 10.6 #2, 3c).
// EscapeState의 상태 목록은 internal이다 — 같은 어셈블리의 게임 코드는 쓰기를 EscapeStateWriter로만 하고(AgentBoundaryTests가 지킨다),
// 시험과 에디터 도구만 목록을 직접 만들 수 있다. 다른 어셈블리(TagOfChaos.Photon·TagOfChaos.Net*)에는 열지 않는다.
[assembly: InternalsVisibleTo("TagOfChaos.EditorTests")]
[assembly: InternalsVisibleTo("TagOfChaos.Editor")]
