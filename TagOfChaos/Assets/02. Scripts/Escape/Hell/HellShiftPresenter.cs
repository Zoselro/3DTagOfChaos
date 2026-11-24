using System.Collections.Generic;
using UnityEngine;

// HeavenOfBakery 지옥 변신(Request1009Plan.md §99.3). EscapeManager.Start가 HOB에서만 붙인다.
// 방장 상태에서 정한 지옥 정도(HellShift.Level)로 바로 바꾸지 않고, 한 단계(재료 하나)를 TransitionSeconds에 걸쳐 서서히 다가간다.
public class HellShiftPresenter : MonoBehaviour
{
    public const float TransitionSeconds = CookieBuildingTrigger.StepSeconds;   // §99.18 한 단계 12초(로켓 완성은 RocketCompleteTrigger.RushSeconds)

    private readonly List<IMoodLayer> layers = new List<IMoodLayer>();
    private EscapeManager manager;
    private float shown;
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
        HellTarget target = HellShift.Evaluate(s);   // 쿠키 재료(한 단계 12초) 또는 로켓 완성(4초, §101.4) 중 큰 쪽
        if (!synced && s != null) { shown = target.Level; synced = true; }   // 늦게 들어온 화면은 처음 한 번 바로 맞춘다
        shown = Mathf.MoveTowards(shown, target.Level, Time.deltaTime / target.SecondsPerUnit);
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
