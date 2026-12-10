using UnityEngine;

// 영역 환경음(2026-10-03, Request1003Plan.md §4): 듣는 위치(AudioListenerAnchor — 캐릭터 머리)가 상자 안에 들어오면 2D 반복음을 서서히 키우고
// 배경음을 낮춘다. 나가면 반대로. 진저브레드 지하(나선 통로·터널·유적 홀)의 바람·물방울 소리에 쓴다.
// 상자는 월드 좌표(여러 개 = 합집합). 배치는 각 맵 빌더가 한다(옛 Game_ 맵용 AmbientPlacer는 §47 CL5에서 없앴다).
// 맵 바탕 환경음(SoundPlan.md S7 — 새·바람·멀리 오르골 등)도 같은 컴포넌트로, 맵 전체(땅 위) 상자에 배경음 배율 1(건드리지 않음)로 둔다.
// 배경음 배율은 1보다 작을 때만 바꾼다 — 바탕 환경음과 지하 동굴이 겹쳐 전환될 때 서로 덮어쓰지 않게.
// 지옥판 짝(HellCounterpart)이 있는 소리(HOB 바탕 AmbBakery)는 지옥 정도(HellShiftPresenter.Shown)를 따라 지옥판(AmbBakeryHell)과
// equal-power로 점점 섞는다(Request1202Plan §10). 지옥판은 음량이 0보다 클 때만 재생 칸을 쓴다. 짝이 없는 소리는 예전 그대로다.
public class AmbientZone : MonoBehaviour
{
    [SerializeField] private SoundId sound = SoundId.None;
    [SerializeField] private Bounds[] boxes = new Bounds[0];
    [SerializeField, Min(0.05f)] private float fadeSeconds = 1.5f;
    [Tooltip("영역 안에서 배경음 배율(0 = 끔)")]
    [SerializeField, Range(0f, 1f)] private float musicGainInside = 0.15f;

    private AudioHandle handle;
    private AudioHandle hellHandle; // §10 지옥판 짝 — 음량이 0보다 클 때만 재생
    private float level;

    private bool DucksMusic => musicGainInside < 1f;

    public bool Contains(Vector3 point)
    {
        foreach (Bounds b in boxes) if (b.Contains(point)) return true;
        return false;
    }

    // §10 하늘 바탕음의 지옥판 짝(순수 계산). 짝이 없으면 None.
    public static SoundId HellCounterpart(SoundId s) => s == SoundId.AmbBakery ? SoundId.AmbBakeryHell : SoundId.None;

    // §10 지옥 정도(0~1로 자름)에 따른 equal-power 섞기 배율(순수 계산): 하늘 cos(s·π/2), 지옥 sin(s·π/2).
    public static void HellBlend(float shown, out float sky, out float hell)
    {
        float angle = Mathf.Clamp01(shown) * (Mathf.PI * 0.5f);
        sky = Mathf.Cos(angle);
        hell = Mathf.Sin(angle);
    }

    private void Update()
    {
        bool inside = Contains(AudioListenerAnchor.Position); // 듣는 위치 = 캐릭터 머리(DistanceFadePlan.md §2.1)
        float target = inside ? 1f : 0f;
        SoundId hellSound = HellCounterpart(sound);
        bool steady = Mathf.Approximately(level, target) && (target == 0f || handle.IsPlaying);
        if (steady && (hellSound == SoundId.None || level <= 0f)) return; // 짝이 있으면 영역 안에서도 지옥 정도를 계속 따라간다

        if (!steady)
        {
            level = Mathf.MoveTowards(level, target, Time.unscaledDeltaTime / fadeSeconds);
            if (level > 0f && !handle.IsPlaying) handle = GameAudio.StartLoop(sound, null);
            if (DucksMusic) GameAudio.SetMusicZoneGain(Mathf.Lerp(1f, musicGainInside, level));
        }
        if (hellSound == SoundId.None) GameAudio.SetLoopFade(handle, level);
        else ApplyHellBlend(hellSound);
        if (level <= 0f) Stop();
    }

    private void ApplyHellBlend(SoundId hellSound)
    {
        HellBlend(HellShiftPresenter.Shown, out float sky, out float hell);
        GameAudio.SetLoopFade(handle, level * sky);
        float hellLevel = level * hell;
        if (hellLevel > 0f && !hellHandle.IsPlaying) hellHandle = GameAudio.StartLoop(hellSound, null);
        else if (hellLevel <= 0f && hellHandle.IsPlaying) StopHell();
        GameAudio.SetLoopFade(hellHandle, hellLevel);
    }

    private void OnDisable()
    {
        level = 0f;
        Stop();
        if (DucksMusic) GameAudio.SetMusicZoneGain(1f);
    }

    private void Stop()
    {
        handle.Stop();
        handle = default;
        StopHell();
    }

    private void StopHell()
    {
        hellHandle.Stop();
        hellHandle = default;
    }

#if UNITY_EDITOR
    public void EditorSetup(SoundId value, Bounds[] worldBoxes, float musicGain)
    {
        sound = value;
        boxes = worldBoxes;
        musicGainInside = musicGain;
    }
#endif
}
