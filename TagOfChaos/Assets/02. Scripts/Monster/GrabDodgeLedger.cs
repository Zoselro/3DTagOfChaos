using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Request1207 #1: 잡기는 술래가 잡기를 시작한 순간으로 판정한다 — 구르기 무적도 "그 순간에 구르는 중이었는가"로 본다.
// 모든 화면이 캐릭터의 구르기 무적(IsDodgeInvulnerable)이 켜진 시각(공용 시계)을 기록해 둔다. 방장이 바뀌어도 새 방장이 이미 기록을 갖고 있다.
public sealed class GrabDodgeLedger : MonoBehaviour
{
    private static GrabDodgeLedger instance;
    private static readonly DodgeSpans spans = new DodgeSpans();

    public static DodgeSpans Spans => spans;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject(nameof(GrabDodgeLedger));
        DontDestroyOnLoad(go);
        instance = go.AddComponent<GrabDodgeLedger>();
    }

    private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;
    private void OnDestroy() { if (instance == this) instance = null; }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => spans.Clear();

    // 캐릭터는 몇 명뿐이라 매 프레임 상태 하나씩만 읽는다.
    private void Update()
    {
        IReadOnlyList<IGameCharacter> all = CharacterRegistry.All;
        double now = NetAuthority.Time;
        for (int i = 0; i < all.Count; i++)
        {
            IGameCharacter c = all[i];
            if (!CharacterRegistry.IsAlive(c) || c.View == null) continue;
            spans.Observe(c.View.ViewID, c.IsDodgeInvulnerable, now);
        }
    }

    // 그 시각(공용 시계)에 구르기 무적이었는지(DodgeSpans 규칙). 기록이 없으면 지금 상태로 본다(옛 규칙).
    public static bool WasDodgingAt(HideOrSeekPlayer cookie, double at)
    {
        bool now = cookie.IsDodgeInvulnerable;
        return cookie.View != null ? spans.WasDodgingAt(cookie.View.ViewID, now, at) : now;
    }
}

// 캐릭터마다 지금 구르기 무적이 켜진 시각 — 순수 계산(시험).
// 방장 판정은 예전보다 더 거절하지 않는다: 지금 구르는 중이 아니면 구르기로 거절하지 않고(예전과 같음),
// 지금 구르는 중이어도 그 구르기가 술래가 잡기를 시작한 뒤에 시작됐으면 받아들인다(Request1207 #1).
public sealed class DodgeSpans
{
    private struct Span
    {
        public bool Dodging;
        public double StartedAt;
    }

    private readonly Dictionary<int, Span> spans = new Dictionary<int, Span>();

    public void Observe(int id, bool dodging, double now)
    {
        bool known = spans.TryGetValue(id, out Span s);
        if (known && s.Dodging == dodging) return;
        // 처음 볼 때 이미 구르는 중이면 언제 시작했는지 모른다 — 아주 오래전으로 둬 옛 규칙(거절)대로 판정한다.
        spans[id] = new Span { Dodging = dodging, StartedAt = !dodging ? s.StartedAt : known ? now : double.NegativeInfinity };
    }

    // at 시각에 구르는 중이었는지(지금도 구르는 중일 때만 true일 수 있다). 기록이 아직 이번 구르기의 시작을 못 봤으면 지금 상태(옛 규칙).
    public bool WasDodgingAt(int id, bool dodgingNow, double at)
    {
        if (!dodgingNow) return false;
        if (!spans.TryGetValue(id, out Span s) || !s.Dodging) return true;
        return s.StartedAt <= at;
    }

    public void Clear() => spans.Clear();
}
