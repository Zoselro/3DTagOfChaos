using System.Runtime.CompilerServices;

// 감싸는 층(Request1009Plan.md §115). PlayerId 같은 값의 생성자는 internal — 백엔드 어셈블리와 시험만 만들 수 있다(캡슐화).
[assembly: InternalsVisibleTo("TagOfChaos.Net.Photon")]
[assembly: InternalsVisibleTo("TagOfChaos.Net.Steam")]
[assembly: InternalsVisibleTo("TagOfChaos.EditorTests")]
