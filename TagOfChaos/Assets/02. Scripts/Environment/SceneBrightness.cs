using System.Collections.Generic;
using UnityEngine;

// Request1127 16부 B: 장면 밝기 배율의 기준값(원래 조명 값)을 장면에 남겨 두는 데이터. 편집기 도구(SceneBrightnessTool)가
// "원래 값 × 배율"로 다시 계산하므로 몇 번 적용해도 배율이 겹치지 않고, 배율 1로 되돌릴 수도 있다. 실행 중에는 아무 일도 하지 않는다.
[DisallowMultipleComponent]
public sealed class SceneBrightness : MonoBehaviour
{
    [System.Serializable]
    public struct LightBase
    {
        public Light light;
        public float intensity;
    }

    [SerializeField] private float factor = 1f;
    [SerializeField] private bool captured;
    [SerializeField] private Color ambientSky, ambientEquator, ambientGround, ambientLight, fogColor, cameraBackground;
    [SerializeField] private List<LightBase> lights = new List<LightBase>();

    public float Factor => factor;
    public const string SkyBrightnessProperty = "_Brightness";
    public bool Captured => captured;

#if UNITY_EDITOR
    // 처음 한 번 지금 값을 기준으로 기억한다(이미 기억했으면 그대로)
    public void EditorCapture(Camera camera, IEnumerable<Light> sceneLights)
    {
        if (captured) return;
        captured = true;
        ambientSky = RenderSettings.ambientSkyColor;
        ambientEquator = RenderSettings.ambientEquatorColor;
        ambientGround = RenderSettings.ambientGroundColor;
        ambientLight = RenderSettings.ambientLight;
        fogColor = RenderSettings.fogColor;
        cameraBackground = camera != null ? camera.backgroundColor : Color.black;
        lights.Clear();
        foreach (Light l in sceneLights) lights.Add(new LightBase { light = l, intensity = l.intensity });
    }

    // 기준값 × value를 장면에 쓴다. 바꾼 조명 수를 돌려준다.
    public int EditorApply(float value, Camera camera)
    {
        factor = value;
        RenderSettings.ambientSkyColor = Scale(ambientSky, value);
        RenderSettings.ambientEquatorColor = Scale(ambientEquator, value);
        RenderSettings.ambientGroundColor = Scale(ambientGround, value);
        RenderSettings.ambientLight = Scale(ambientLight, value);
        RenderSettings.fogColor = Scale(fogColor, value);
        if (camera != null) camera.backgroundColor = Scale(cameraBackground, value);
        int n = 0;
        foreach (LightBase b in lights)
            if (b.light != null) { b.light.intensity = b.intensity * value; n++; }
        ApplySky(value);
        return n;
    }

    // Request1202Plan.md 11장 Q12: 하늘(TagOfChaos/Sky)의 밝기 배율도 같은 값으로(하늘만 밝게 남지 않게). 하늘 머티리얼은 씬마다 따로라 다른 씬으로 번지지 않는다.
    // skybox가 없거나 _Brightness가 없으면 건너뛴다. 머티리얼 에셋 저장은 호출한 도구가 한다.
    public static bool ApplySky(float value)
    {
        Material sky = RenderSettings.skybox;
        if (sky == null || !sky.HasProperty(SkyBrightnessProperty)) return false;
        sky.SetFloat(SkyBrightnessProperty, value);
        UnityEditor.EditorUtility.SetDirty(sky);
        return true;
    }

    // 하늘 적용 도구(SkyProfileApplier)가 안개 기준색을 지평선 색으로 바꿀 때: 기준을 갈아 끼우고 지금 배율을 곱해 쓴다(순서가 바뀌어도 배율 유지).
    public void EditorRebaseFog(Color baseFog)
    {
        fogColor = baseFog;
        RenderSettings.fogColor = Scale(baseFog, captured ? factor : 1f);
    }

    public static Color Scale(Color c, float value) => new Color(c.r * value, c.g * value, c.b * value, c.a);
#endif
}
