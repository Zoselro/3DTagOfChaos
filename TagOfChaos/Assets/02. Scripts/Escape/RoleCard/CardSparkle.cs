using UnityEngine;

// Request1127 10부: 카드 앞면이 펼쳐졌을 때 약간의 반짝임(추상화 — 표시 담당은 ICardSparkle만 안다).
public interface ICardSparkle
{
    RectTransform Root { get; }
    void Play(Color tint);
    void Stop();
}

// 카드 테두리 둘레에서 작은 네 갈래 별이 깜박인다: 뒤집히는 순간 몇 개 + 앞면 동안 조금씩.
// ParticleSystem으로 시뮬레이션하고 UiParticleGraphic이 Overlay UI에 그린다.
public sealed class ParticleCardSparkle : ICardSparkle
{
    public const int MaxStars = 16;
    public const int BurstStars = 8;
    private const float StarsPerSecond = 3f;

    private readonly ParticleSystem system;

    public RectTransform Root { get; }
    public ParticleSystem System => system;

    public ParticleCardSparkle(Transform parent, Vector2 cardSize)
    {
        var go = new GameObject("Sparkle", typeof(RectTransform), typeof(CanvasRenderer));
        Root = (RectTransform)go.transform;
        Root.SetParent(parent, false);
        Root.anchorMin = Root.anchorMax = new Vector2(0.5f, 0.5f);
        Root.sizeDelta = cardSize;

        var emitter = new GameObject("Emitter", typeof(RectTransform), typeof(ParticleSystem)); // 렌더러는 CanvasRenderer와 한 오브젝트에 둘 수 없다
        emitter.transform.SetParent(Root, false);
        system = emitter.GetComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = system.main;
        main.playOnAwake = false;
        main.loop = true;
        main.duration = 1f;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Local;
        main.useUnscaledTime = true;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate; // 렌더러를 꺼 두므로 "안 보임"으로 멈추지 않게
        main.maxParticles = MaxStars;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.8f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(cardSize.y * 0.035f, cardSize.y * 0.07f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI / 4f);

        var shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.BoxEdge; // 납작한 상자의 모서리 = 카드 테두리
        shape.scale = new Vector3(cardSize.x * 0.96f, cardSize.y * 0.97f, 0f);

        var vel = system.velocityOverLifetime; // 둘레에서 살짝 떠다님(UI 단위/초)
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.Local;
        vel.x = new ParticleSystem.MinMaxCurve(-10f, 10f);
        vel.y = new ParticleSystem.MinMaxCurve(-6f, 14f);
        vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        var emission = system.emission;
        emission.rateOverTime = StarsPerSecond;

        var size = system.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.35f, 1f), new Keyframe(1f, 0f)));

        var color = system.colorOverLifetime;
        color.enabled = true;
        var fade = new Gradient();
        fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                     new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
        color.color = fade;

        go.AddComponent<UiParticleGraphic>().Init(system, UiSoftSprites.Star.texture);
    }

    public void Play(Color tint)
    {
        var main = system.main;
        main.startColor = new ParticleSystem.MinMaxGradient(tint, Color.Lerp(tint, Color.white, 0.35f)); // 같은 계열 — 흰색으로 바래지 않게
        system.Clear();
        system.Play();
        system.Emit(BurstStars);
    }

    public void Stop() => system.Stop(true, ParticleSystemStopBehavior.StopEmitting); // 남은 별은 저절로 사라진다
}
