using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// 맵 하늘 값 표(Request1202Plan.md 11장 "하늘"): 씬마다 한 줄. SkyProfileApplier가 이 값을 하늘 머티리얼(TagOfChaos/Sky)에 쓰고
// 씬의 RenderSettings.skybox·메인 카메라 Skybox 모드·안개색(= 지평선 색)을 맞춘다. 해 조명·주변광·안개 밀도는 건드리지 않는다.
// 지옥 정도(_Hell)는 판에서 바뀌는 값이라 표에 없다(머티리얼에는 0으로 쓴다). 밝기 배율(_Brightness)은 SceneBrightness가 정하므로 표도 적용 도구도 건드리지 않는다.
public class SkyProfile : ScriptableObject
{
    public const string AssetPath = "Assets/09. Environment/Sky/SkyProfiles.asset";
    public const string ShaderName = "TagOfChaos/Sky";
    public const string HellProperty = "_Hell";
    public const string BrightnessProperty = "_Brightness";
    public const string ExposureProperty = "_Exposure";

    [Serializable]
    public class Entry
    {
        public string scenePath;              // Assets/Scenes/.../<Scene>.unity
        public Material material;             // Sky_<Scene>.mat

        [Header("Gradient")]
        public Color top = Color.black;
        public Color horizon = Color.gray;    // 안개색도 이 색
        public Color bottom = Color.black;
        public float topPower = 0.8f;
        public float bottomPower = 0.6f;

        [Header("Clouds")]
        public Color cloudLit = Color.white;
        public Color cloudShade = Color.gray;
        [Range(0f, 1f)] public float cloudCover = 0.5f;
        public float cloudScale = 1.5f;
        [Range(0.01f, 0.4f)] public float cloudSoftness = 0.08f;   // 구름 경계 폭(작을수록 또렷)
        [Range(0f, 1f)] public float cloudAlpha = 0.9f;
        public float cloudSpeed = 0.004f;     // 아주 천천히
        public Vector2 cloudDir = new Vector2(1f, 0.3f);

        [Header("Sun or moon")]
        public bool sunOn;
        public Vector3 sunDir = new Vector3(0.4f, 0.35f, 0.8f);
        public Color sunColor = Color.white;
        public float sunSize = 0.04f;
        public float sunHalo = 0.4f;
        [Range(0f, 1f)] public float sunDetail;   // 달 표면 무늬

        [Header("Glow")]
        public Vector3 glowDir = new Vector3(0f, 0.1f, 1f);
        public Color glowColor = Color.white;
        public float glowStrength;
        public float glowPower = 6f;

        [Header("Sun rays")]
        public float rayStrength;

        [Header("Hell swirl")]
        public Color hellBright = new Color(1f, 0.25f, 0.12f);
        public Color hellDark = new Color(0.35f, 0.02f, 0.04f);
        public float hellSpin = 0.0524f;      // rad/s, 2분에 한 바퀴
        public float hellTwist = 4f;

        [Header("Output")]
        public float exposure = 1f;

        public string SceneName => Path.GetFileNameWithoutExtension(scenePath);

        public void WriteTo(Material m)
        {
            m.SetColor("_TopColor", top);
            m.SetColor("_HorizonColor", horizon);
            m.SetColor("_BottomColor", bottom);
            m.SetFloat("_TopPower", topPower);
            m.SetFloat("_BottomPower", bottomPower);
            m.SetColor("_CloudColorA", cloudLit);
            m.SetColor("_CloudColorB", cloudShade);
            m.SetFloat("_CloudCover", cloudCover);
            m.SetFloat("_CloudScale", cloudScale);
            m.SetFloat("_CloudSoftness", cloudSoftness);
            m.SetFloat("_CloudAlpha", cloudAlpha);
            m.SetFloat("_CloudSpeed", cloudSpeed);
            m.SetVector("_CloudDir", new Vector4(cloudDir.x, 0f, cloudDir.y, 0f));
            m.SetFloat("_SunOn", sunOn ? 1f : 0f);
            m.SetVector("_SunDir", sunDir);
            m.SetColor("_SunColor", sunColor);
            m.SetFloat("_SunSize", sunSize);
            m.SetFloat("_SunHalo", sunHalo);
            m.SetFloat("_SunDetail", sunDetail);
            m.SetVector("_GlowDir", glowDir);
            m.SetColor("_GlowColor", glowColor);
            m.SetFloat("_GlowStrength", glowStrength);
            m.SetFloat("_GlowPower", glowPower);
            m.SetFloat("_RayStrength", rayStrength);
            m.SetColor("_HellColorA", hellBright);
            m.SetColor("_HellColorB", hellDark);
            m.SetFloat("_HellSpin", hellSpin);
            m.SetFloat("_HellTwist", hellTwist);
            m.SetFloat(ExposureProperty, exposure);
            m.SetFloat(HellProperty, 0f);
            // _Brightness는 SceneBrightness(밝기 도구)의 몫이라 쓰지 않는다 — 다시 적용해도 대기실 1.3배가 1로 돌아가지 않게.
        }
    }

    public List<Entry> entries = new List<Entry>();

    public Entry Find(string sceneName) => entries.Find(e => e != null && e.SceneName == sceneName);
}
