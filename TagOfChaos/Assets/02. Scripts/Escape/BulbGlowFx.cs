using UnityEngine;

// 전구 건물 꼭대기 전구의 빛(Request1009Plan.md §100.13) — 항상 은은하게 숨 쉬듯 빛나고, 그 재료 건물이 가동되면(전구를 넣으면) 더 밝아진다.
// 파티클(빛무리·빛 알갱이)과 Point Light는 에디터 도구(MeshyBuildingSetup)가 ParticleFxKit로 만들어 붙인다. 겉모습만 — 네트워크와 무관.
public class BulbGlowFx : MonoBehaviour
{
    [SerializeField] private ParticleSystem halo;
    [SerializeField] private ParticleSystem motes;
    [SerializeField] private Light glow;
    [SerializeField] private float idleIntensity = 2.2f;
    [SerializeField] private float litIntensity = 4.5f;
    [SerializeField] private Color idleColor = new Color(1f, 0.86f, 0.45f, 0.35f);
    [SerializeField] private Color litColor = new Color(1f, 0.95f, 0.7f, 0.6f);

    public const float CheckInterval = 0.5f;
    public const float BreathSpeed = 1.6f;
    public const float BreathAmount = 0.15f;

    private QuadrantBuilding building;
    private float nextCheck;
    private bool lit;

    public bool Lit => lit;

    public static float Breath(float time) => 1f + BreathAmount * Mathf.Sin(time * BreathSpeed);

    private void Start()
    {
        building = GetComponentInParent<QuadrantBuilding>();
        Apply(false);
    }

    private void Update()
    {
        if (Time.time >= nextCheck)
        {
            nextCheck = Time.time + CheckInterval;
            bool on = building != null && building.IsRepaired;
            if (on != lit) Apply(on);
        }
        if (glow != null) glow.intensity = (lit ? litIntensity : idleIntensity) * Breath(Time.time);
    }

    private void Apply(bool on)
    {
        lit = on;
        if (halo != null) { var main = halo.main; main.startColor = on ? litColor : idleColor; }
        if (motes != null) { var e = motes.emission; e.rateOverTime = on ? 24f : 10f; }
    }

#if UNITY_EDITOR
    public void EditorBind(ParticleSystem haloSystem, ParticleSystem moteSystem, Light light) { halo = haloSystem; motes = moteSystem; glow = light; }
#endif
}
