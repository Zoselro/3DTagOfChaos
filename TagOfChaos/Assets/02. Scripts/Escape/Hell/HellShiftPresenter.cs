using System.Collections.Generic;
using UnityEngine;

// HeavenOfBakery 지옥 변신(Request1009Plan.md §99.3). EscapeManager.Start가 HOB에서만 붙인다.
// 방장 상태에서 정한 지옥 정도(HellShift.Level)로 바로 바꾸지 않고, 한 단계(재료 하나)를 TransitionSeconds에 걸쳐 서서히 다가간다.
public class HellShiftPresenter : MonoBehaviour
{
    public const float TransitionSeconds = 12f;   // §99.18 한 단계 12초

    private readonly List<IMoodLayer> layers = new List<IMoodLayer>();
    private EscapeManager manager;
    private float shown, stepSize = 1f;
    private bool captured, synced;

    public static float Shown { get; private set; }     // 음악(MusicDirector)이 읽는다
    public static HellShiftPresenter Current { get; private set; }

    public void Init(EscapeManager owner) => manager = owner;

    private void Start()
    {
        Current = this;
        layers.Add(new SkyMoodLayer());
        layers.Add(new CloudMoodLayer());
        layers.Add(new FireVfxMoodLayer(transform));
        foreach (IMoodLayer l in layers) l.Capture();
        captured = true;
        Shown = 0f;
    }

    private void Update()
    {
        if (!captured) return;
        EscapeState s = manager != null ? manager.State : null;
        float target = HellShift.Level(s);
        if (s != null && s.RequiredBuildings > 1) stepSize = 1f / (s.RequiredBuildings - 1);
        if (!synced && s != null) { shown = target; synced = true; }   // 늦게 들어온 화면은 처음 한 번 바로 맞춘다
        shown = Mathf.MoveTowards(shown, target, stepSize * Time.deltaTime / TransitionSeconds);
        Shown = shown;
        foreach (IMoodLayer l in layers) l.Apply(shown);
    }

    private void OnDestroy()
    {
        if (captured) foreach (IMoodLayer l in layers) l.Restore();
        if (Current == this) Current = null;
        Shown = 0f;
    }
}
