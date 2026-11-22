using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Media;
using UnityEditor.SceneManagement;
using UnityEngine;

// §94 HeavenOfBakery 90초 시네마틱(Request1009Plan.md §94, 콘티 문서 "TagOfChaos 90초 시네마틱 콘티").
// 게임 씬을 복사한 촬영 전용 씬에서 꼭두각시 배우·카메라·조각 애니메이션·파티클을 "시각 t의 함수"로 놓는다(상태 없음 → 어느 프레임이든 같은 모습).
// 편집 화면에서 카메라를 RenderTexture로 그려 MediaEncoder로 MP4를 만든다(Play Mode·네트워크 없음, 추가 패키지 없음).
// 음악·효과음·자막·로고는 영상 밖에서 합친다(transfer/P94).
public static class CineHOB
{
    public const string SourceScene = "Assets/Scenes/Maps/HeavenOfBakery.unity";
    public const string ScenePath = "Assets/Scenes/Cinematic/Cinematic_HeavenOfBakery.unity";
    public const float Duration = 90f;
    private const string RootName = "_Cinematic";

    // ------------------------------------------------------------------ 씬 만들기

    [MenuItem("Tools/TagOfChaos/Cinematic/§94 Build HOB Cinematic Scene")]
    public static void BuildMenu() => Debug.Log(BuildScene());

    public static string BuildScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "play mode";
        if (!AssetDatabase.IsValidFolder("Assets/Scenes/Cinematic")) AssetDatabase.CreateFolder("Assets/Scenes", "Cinematic");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null && !AssetDatabase.CopyAsset(SourceScene, ScenePath)) return "copy failed";
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        // 게임 진행용(관리자·UI·상자 자리·탈출 빛기둥)은 끈다 — 화면에 보이는 맵만 쓴다
        foreach (string n in new[] { "GameSceneCore", "Exits" })
        {
            GameObject g = Find(n);
            if (g != null) g.SetActive(false);
        }
        foreach (Transform t in AllTransforms())
            if (t.name.StartsWith("CHEST_Slot_")) t.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Reset();
        return "scene " + ScenePath;
    }

    // ------------------------------------------------------------------ 배우·소품

    private sealed class Actor
    {
        public string Name;
        public Transform Root;
        public CinePuppet Puppet;
        public readonly List<(float t, Vector3 p)> Path = new List<(float, Vector3)>();
        public readonly List<(float t, AnimationClip clip, float speed, bool loop)> Anims = new List<(float, AnimationClip, float, bool)>();
        public readonly List<(float a, float b)> Visible = new List<(float, float)>();
        public readonly List<(float t, float yaw)> Yaw = new List<(float, float)>();
        public float Scale = 1f;
        public bool Ground;
        public float GroundUntil = float.MaxValue; // 이 시각부터는 땅에 붙이지 않는다(뛰어내림·비행)
    }

    private sealed class Frac
    {
        public string Target, Set;
        public float T0, Speed;
        public Vector3 Push;
        public Transform Root;
        public Renderer[] Original;
        public GameObject Wrap, Model;
        public AnimationClip Clip;
        public bool RoomKeepFloor;
    }

    private sealed class Fx
    {
        public ParticleSystem Ps;
        public float T0;
        public Func<float, Vector3> At;
    }

    private static readonly Dictionary<string, Actor> actors = new Dictionary<string, Actor>();
    private static readonly List<Frac> fracs = new List<Frac>();
    private static readonly List<Fx> fxs = new List<Fx>();
    private static Dictionary<string, AnimationClip> clips;
    private static Transform root, rocket, balloon, glider, carriage, witch, giantRoot;
    private static Vector3 rocketBase;
    private static Camera cam;
    private static Renderer overlay;
    private static Material overlayMat;
    private static Light sun;
    private static float sunIntensity;
    private static Color sunColor, ambient;
    private static Material skyOriginal, skyClone;
    private static readonly List<GameObject> doors = new List<GameObject>();
    private static bool ready;

    // 스크립트를 다시 읽기 전에 빛·하늘을 되돌린다(어둡게 바꾼 하늘이 원본으로 잘못 남지 않게)
    [InitializeOnLoadMethod]
    private static void Hook() => AssemblyReloadEvents.beforeAssemblyReload += Reset;

    public static void Reset()
    {
        if (root != null) UnityEngine.Object.DestroyImmediate(root.gameObject);
        foreach (Frac f in fracs) if (f.Wrap != null) UnityEngine.Object.DestroyImmediate(f.Wrap);
        RestoreLook();
        if (rocket != null) { rocket.position = rocketBase; rocket.gameObject.SetActive(true); }
        if (witch != null) witch.gameObject.SetActive(true);
        foreach (GameObject d in doors) if (d != null) d.SetActive(true);
        actors.Clear(); fracs.Clear(); fxs.Clear(); doors.Clear();
        root = null; ready = false; clips = null;
    }

    private static GameObject Find(string name)
    {
        foreach (Transform t in AllTransforms()) if (t.name == name) return t.gameObject;
        return null;
    }

    private static IEnumerable<Transform> AllTransforms()
    {
        foreach (GameObject g in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            foreach (Transform t in g.GetComponentsInChildren<Transform>(true)) yield return t;
    }

    private static AnimationClip C(string name)
    {
        if (clips == null)
        {
            clips = new Dictionary<string, AnimationClip>();
            foreach (string ctl in new[] { "Assets/Animation/PlayerAnimator.controller", "Assets/Animation/MonsterAnimator.controller", "Assets/09. Environment/Witch/WitchAnimator.controller" })
            {
                var ac = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ctl);
                if (ac == null) continue;
                string prefix = ctl.Contains("Witch") ? "Witch_" : ctl.Contains("Monster") ? "Monster_" : "";
                foreach (AnimationClip c in ac.animationClips)
                {
                    string key = c.name.StartsWith(prefix) ? c.name : prefix + c.name;
                    if (!clips.ContainsKey(key)) clips[key] = c;
                }
            }
            var gs = Resources.Load<GiantSettingsSO>("Escape/GiantSettings");
            if (gs != null)
            {
                clips["Giant_Idle"] = gs.IdleClip; clips["Giant_Walk"] = gs.WalkClip; clips["Giant_Stomp"] = gs.StompClip;
            }
        }
        if (!clips.TryGetValue(name, out AnimationClip clip)) throw new Exception("clip not found: " + name);
        return clip;
    }

    private static GameObject Spawn(string prefabPath, string name)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (src == null) throw new Exception("missing " + prefabPath);
        var go = (GameObject)UnityEngine.Object.Instantiate(src);
        go.name = name;
        // 게임 스크립트·물리를 걷어 낸 그림만 남긴다(꼭두각시)
        // 뒤에서부터 지운다 — 의존하는 스크립트(예: PhotonView를 요구하는 것)가 먼저 지워지게
        for (int pass = 0; pass < 4; pass++)
        {
            Component[] all = go.GetComponentsInChildren<Component>(true);
            for (int i = all.Length - 1; i >= 0; i--)
            {
                Component c = all[i];
                if (c == null || c is Transform || c is Renderer || c is MeshFilter || c is Animator || c is LODGroup || c is ParticleSystem || c is Light) continue;
                UnityEngine.Object.DestroyImmediate(c, false);
            }
        }
        go.transform.SetParent(root, false);
        return go;
    }

    private static Actor Add(string name, string prefab, Material skin = null)
    {
        var go = Spawn(prefab, name);
        if (skin != null) foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = skin;
        foreach (SkinnedMeshRenderer r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.updateWhenOffscreen = true; // 커진 몸·큰 동작이 경계 상자 밖으로 나가 잘리지 않게
        var a = new Actor { Name = name, Root = go.transform, Puppet = go.AddComponent<CinePuppet>(), Ground = true };
        actors[name] = a;
        return a;
    }

    private static void P(Actor a, float t, float x, float y, float z) => a.Path.Add((t, new Vector3(x, y, z)));
    private static void A(Actor a, float t, string clip, float speed = 1f, bool loop = true) => a.Anims.Add((t, C(clip), speed, loop));
    private static void Show(Actor a, float from, float to) => a.Visible.Add((from, to));
    private static void Y(Actor a, float t, float yaw) => a.Yaw.Add((t, yaw));

    // ------------------------------------------------------------------ 연출(콘티 24샷)

    private static void Setup()
    {
        if (ready) return;
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != ScenePath) throw new Exception("open " + ScenePath + " first (BuildScene)");
        // 스크립트를 다시 읽은 뒤 남아 있는 지난 배우·조각(저장 안 되는 물체)을 먼저 지운다
        foreach (GameObject g in Resources.FindObjectsOfTypeAll<GameObject>())
            if (g != null && g.scene.IsValid() && g.transform.parent == null && (g.name == RootName || g.name.StartsWith("Frac_"))) UnityEngine.Object.DestroyImmediate(g);
        var rg = new GameObject(RootName) { hideFlags = HideFlags.DontSave };
        root = rg.transform;

        Material cookieSkin = AssetDatabase.LoadAssetAtPath<Material>("Assets/05. Materials/Character/Cookie_BaseSkin_A.mat");
        const string chr = "Assets/04. Prefabs/Characters/";

        // C4 기본 쿠키 — 잼 공장에 숨었다 잡힌다
        Actor c4 = Add("Cookie_Basic", "Assets/04. Prefabs/Resources/HideOrSeekPlayer.prefab", null);
        foreach (Transform t in c4.Root.GetComponentsInChildren<Transform>(true)) if (t.name == "Nameplate") t.gameObject.SetActive(false);
        Show(c4, 0f, 9.7f); Show(c4, 25f, 28.2f);
        P(c4, 0f, 12, 0, -10); P(c4, 5f, 12, 0, -10); P(c4, 8f, 4, 0, -24); P(c4, 9.0f, 0.5f, 0, -30f); P(c4, 9.7f, 0, 1.6f, -33.5f);
        P(c4, 25f, 0, 0, -30.5f); P(c4, 26.0f, 2.2f, 0, -27.2f); P(c4, 28.2f, 2.2f, 0, -27.2f);
        A(c4, 0f, "Cookie_Idle"); A(c4, 5f, "Cookie_Run"); A(c4, 25f, "Cookie_Run"); A(c4, 26.1f, "Cookie_BalloonTrapped");

        // C1 붕어빵 소년 — 쫓기다 피하고, 하늘 섬 끝에서 패러글라이더로 탈출
        Actor c1 = Add("Cookie_Bungeo", chr + "CHR_Bungeo.prefab");
        Show(c1, 0f, 25.5f); Show(c1, 60.9f, 90f);
        c1.GroundUntil = 70.9f;
        P(c1, 0f, 20, 0, 42); P(c1, 8f, 20, 0, 42); P(c1, 8.01f, 8, 0, 24); P(c1, 16f, 8, 0, 24); P(c1, 19f, 15.5f, 0, 33.5f); P(c1, 20.1f, 18.6f, 0, 33.2f); P(c1, 21.5f, 24, 0, 40); P(c1, 25f, 36, 0, 54);
        P(c1, 60.89f, 30, 0, 8); P(c1, 60.9f, 30, 0, 8); P(c1, 65f, 52, 0, 28);
        P(c1, 65.01f, -4, 48, 142); P(c1, 67.6f, 30, 48, 196); P(c1, 70f, 6, 48, 238); P(c1, 71f, 2, 48, 252); P(c1, 72.5f, 2, 41, 264); P(c1, 82f, 2, 26, 330); P(c1, 90f, 2, 15, 395);
        A(c1, 0f, "Cookie_Idle"); A(c1, 6.0f, "Cookie_Dance_HandsUp"); A(c1, 7.8f, "Cookie_Idle");
        A(c1, 16f, "Cookie_Run"); A(c1, 19.55f, "Cookie_Dodge_Retimed", 0.6f, false); A(c1, 20.4f, "Cookie_Run");
        A(c1, 61f, "Cookie_Run"); A(c1, 65f, "Cookie_Run"); A(c1, 70.9f, "Cookie_Jumping", 1f, false); A(c1, 72.4f, "Cookie_GlideSit");
        // 고정해 둔 구간(쫓기기 전 상자 앞)은 상자를 보게
        Y(c1, 0f, 120f); Y(c1, 8f, 120f); Y(c1, 8.01f, 30f); Y(c1, 16.05f, 35f);

        // C2 에이드 공주 — 물풍선을 뒤로 던진다
        Actor c2 = Add("Cookie_Lemonade", chr + "CHR_Lemonade.prefab");
        Show(c2, 0f, 25.5f); Show(c2, 60.9f, 77.4f);
        P(c2, 0f, 31, 0, 35); P(c2, 5f, 31, 0, 35); P(c2, 8f, 25.5f, 0, 39.5f); P(c2, 20.6f, 25.5f, 0, 39.5f); P(c2, 21.2f, 24.5f, 0, 41f); P(c2, 22.4f, 24.5f, 0, 41f); P(c2, 25f, 33, 0, 52);
        P(c2, 60.89f, 26, 0, 4); P(c2, 60.9f, 26, 0, 4); P(c2, 65f, 47, 0, 25);
        P(c2, 65.01f, 5, 48, 140); P(c2, 70f, 25, 48, 160); P(c2, 76.5f, 37.5f, 48, 169.2f);
        A(c2, 0f, "Cookie_Idle"); A(c2, 5f, "Cookie_Walking"); A(c2, 8f, "Cookie_Idle"); A(c2, 20.6f, "Cookie_Run"); A(c2, 21.2f, "Cookie_ThrowBalloon", 1f, false); A(c2, 22.4f, "Cookie_Run");
        A(c2, 61f, "Cookie_Run"); A(c2, 65f, "Cookie_Run"); A(c2, 76.5f, "Cookie_Idle");
        Y(c2, 21.15f, 225f); Y(c2, 22.35f, 225f);

        // C3 마카롱 할아버지 — 섬광탄
        Actor c3 = Add("Cookie_Macaron", chr + "CHR_Macaron.prefab");
        Show(c3, 0f, 25.5f); Show(c3, 60.9f, 77.4f);
        P(c3, 0f, 6, 0, 46); P(c3, 5f, 6, 0, 46); P(c3, 8f, 12, 0, 52); P(c3, 8.01f, 2, 0, 38); P(c3, 21.4f, 2, 0, 38); P(c3, 22.6f, 11, 0, 31); P(c3, 23.8f, 11, 0, 31); P(c3, 25f, 6, 0, 24);
        P(c3, 60.89f, 24, 0, 12); P(c3, 60.9f, 24, 0, 12); P(c3, 65f, 44, 0, 33);
        P(c3, 65.01f, 9, 48, 136); P(c3, 70f, 27, 48, 157); P(c3, 76.6f, 38.6f, 48, 170.6f);
        A(c3, 0f, "Cookie_Idle"); A(c3, 5f, "Cookie_Run"); A(c3, 8f, "Cookie_Idle"); A(c3, 22.6f, "Cookie_ThrowBalloon", 1f, false); A(c3, 23.8f, "Cookie_Run");
        A(c3, 61f, "Cookie_Run"); A(c3, 65f, "Cookie_Run"); A(c3, 76.6f, "Cookie_Idle");
        Y(c3, 22.55f, 62f); Y(c3, 23.75f, 62f);

        // 스파이 몽블랑 백작 — 로켓에 탄다
        Actor spy = Add("Spy_Montblanc", chr + "CHR_Montblanc.prefab");
        Show(spy, 26f, 30.1f);
        P(spy, 26f, 44, 0, -2); P(spy, 29.9f, 34.6f, 0, -11.2f);
        A(spy, 26f, "Cookie_Run"); A(spy, 29.6f, "Cookie_Jumping", 1.4f, false);

        // 술래(촉수 괴물)
        Actor seeker = Add("Seeker", "Assets/04. Prefabs/Resources/MonsterPlayer.prefab");
        Show(seeker, 10.4f, 25f); Show(seeker, 25f, 28.2f);
        P(seeker, 10.4f, 0, 1, 3); P(seeker, 12.4f, 0, 0, 11); P(seeker, 16.2f, 0, 0, 11); P(seeker, 19.0f, 11, 0, 27.5f); P(seeker, 19.9f, 16.8f, 0, 32.4f);
        P(seeker, 21f, 18.5f, 0, 35); P(seeker, 24.99f, 18.5f, 0, 35);
        P(seeker, 25f, 5, 0, -21); P(seeker, 26.0f, 3.3f, 0, -24.6f); P(seeker, 28.2f, 3.3f, 0, -24.6f);
        A(seeker, 10.4f, "Monster_Walk"); A(seeker, 12.4f, "Monster_Idle"); A(seeker, 16.2f, "Monster_Walk", 1.8f);
        A(seeker, 19.0f, "Monster_TentacleDashWindup", 1f, false); A(seeker, 19.25f, "Monster_TentacleDash", 1.1f, false); A(seeker, 20.8f, "Monster_Idle");
        A(seeker, 25f, "Monster_Walk", 1.6f); A(seeker, 26.0f, "Monster_GrabKill", 1f, false);
        Y(seeker, 12.4f, 0f); Y(seeker, 16.1f, 0f); Y(seeker, 21f, 45f); Y(seeker, 22.4f, 45f); Y(seeker, 22.5f, -118f); Y(seeker, 24.99f, -118f); Y(seeker, 25.95f, -157f); Y(seeker, 28.2f, -157f);
        Y(c4, 26.0f, 23f); Y(c4, 28.2f, 23f);

        // 거대 괴물(마녀의 괴물) — 술래방 가운데에서 솟는다
        var gs = Resources.Load<GiantSettingsSO>("Escape/GiantSettings");
        Actor giant = Add("Giant", AssetDatabase.GetAssetPath(gs.Model));
        giant.Scale = GiantRules.Scale;
        giant.Ground = false;
        giantRoot = giant.Root;
        Show(giant, 50.5f, 70.5f);
        P(giant, 50.5f, 0, 1, 0); P(giant, 56f, 0, 1, 0); P(giant, 58.6f, 0, 0, -16); P(giant, 61f, 4, 0, -12); P(giant, 65f, 26, 0, 4);
        P(giant, 65.01f, -10.6f, 48, 124.3f); P(giant, 70.5f, -6, 48, 158);
        A(giant, 50.5f, "Giant_Idle"); A(giant, 54.3f, "Giant_Stomp", 1f, false); A(giant, 56f, "Giant_Walk"); A(giant, 58.6f, "Giant_Idle"); A(giant, 61f, "Giant_Walk"); A(giant, 65.01f, "Giant_Walk");
        Y(giant, 50.5f, 45f); Y(giant, 55.9f, 45f);

        // 마녀(씬에 있는 허수아비 마녀)
        GameObject w = Find("Witch");
        witch = w != null ? w.transform : null;
        if (witch != null)
        {
            var wa = new Actor { Name = "Witch", Root = witch, Puppet = witch.GetComponent<CinePuppet>() ?? witch.gameObject.AddComponent<CinePuppet>() };
            wa.Puppet.hideFlags = HideFlags.DontSave;
            actors["Witch"] = wa;
            Show(wa, 38.3f, 47.0f);
            A(wa, 38.3f, "Witch_Rise", 1f, false); A(wa, 41.3f, "Witch_Idle"); A(wa, 44.6f, "Witch_Strike", 1f, false);
        }

        // 로켓(씬의 스파이 로켓)
        GameObject rk = Find("SPY_Rocket_HeavenOfBakery_Root");
        rocket = rk != null ? rk.transform : null;
        // 출발 자리는 맵 표식에서 읽는다(지난 미리보기가 옮겨 둔 로켓 위치를 믿지 않는다)
        GameObject rs = Find("RocketSpawn_00");
        if (rocket != null) rocketBase = rs != null ? rs.transform.position : rocket.position;

        // 물풍선·패러글라이더·호박 마차
        balloon = Spawn("Assets/09. Environment/Escape/Models/ITEM_WaterBalloon.fbx", "Balloon").transform;
        glider = Spawn("Assets/09. Environment/Escape/Models/P90/SK_Paraglider.fbx", "Paraglider").transform;
        carriage = Spawn("Assets/Resources/Escape/PumpkinCarriage.prefab", "PumpkinCarriage").transform;

        // 문: 술래방 앞문은 술래가 나올 때 열린다(숨김)
        GameObject d0 = Find("MonsterDoor_0");
        if (d0 != null) doors.Add(d0);

        // 무너지는 것
        AddFrac("MonsterRoom", "MonsterRoom_HeavenOfBakery", 50.5f, new Vector3(0, 0, 1), 1f, true);
        AddFrac("Building_Q4", "HOB_BLD_JamFactory", 58.3f, new Vector3(0, 0, -1), 0.55f, false);
        AddFrac("HOB_Greenhouse (1)", "HOB_Greenhouse", 61.2f, new Vector3(1, 0, 0), 0.8f, false);
        AddFrac("HOB_House_Strawberry", "HOB_House_Strawberry", 62.3f, new Vector3(-1, 0, 0), 0.8f, false);

        // 파티클(색·수·속도·크기·수명·중력·반경)
        AddFx("Splash", 22.3f, t => SeekerHead(), new Color(0.45f, 0.75f, 1f), 140, 7f, 0.35f, 0.9f, 1.4f, 0.4f);
        AddFx("FlashSpark", 23.55f, t => new Vector3(14.5f, 1.6f, 32.6f), new Color(1f, 1f, 0.9f), 80, 9f, 0.5f, 0.5f, 0f, 0.3f);
        AddFx("RocketSmoke", 30.8f, t => rocketBase + Vector3.up * 0.5f, new Color(0.92f, 0.92f, 0.95f), 260, 9f, 2.4f, 3.5f, -0.2f, 2f);
        AddFx("RocketFlame", 30.8f, t => RocketPos(t) + Vector3.down * 0.6f, new Color(1f, 0.6f, 0.15f), 50, 4f, 0.9f, 0.35f, 0f, 0.4f);
        AddFx("WitchCrumbs", 47.0f, t => new Vector3(0, 150, -335), new Color(0.65f, 0.42f, 0.22f), 900, 70f, 16f, 4f, 9f, 45f);
        AddFx("RoomDust", 50.5f, t => new Vector3(0, 1, 0), new Color(0.85f, 0.78f, 0.68f), 300, 9f, 3f, 3.2f, -0.1f, 9f);
        AddFx("StompDust", 55.1f, t => new Vector3(0, 0.5f, 0), new Color(0.85f, 0.8f, 0.7f), 260, 22f, 3.2f, 2.2f, 0.4f, 6f);
        AddFx("JamDust", 58.4f, t => new Vector3(0, 2, -50), new Color(0.9f, 0.75f, 0.75f), 320, 12f, 4.5f, 3.5f, -0.05f, 18f);
        AddFx("GreenDust", 61.3f, t => new Vector3(58, 2, 0), new Color(0.85f, 0.9f, 0.85f), 160, 9f, 3f, 2.5f, 0f, 8f);
        AddFx("HouseDust", 62.4f, t => new Vector3(-55, 2, -33), new Color(0.95f, 0.8f, 0.8f), 160, 9f, 3f, 2.5f, 0f, 6f);
        AddFx("CarriageSpark", 77.4f, t => new Vector3(38, 49.5f, 172), new Color(1f, 0.75f, 0.3f), 200, 6f, 0.6f, 1.2f, -0.4f, 2.5f);

        // 카메라 + 화면 덮개(섬광·암전)
        var cg = new GameObject("CineCamera");
        cg.transform.SetParent(root, false);
        cam = cg.AddComponent<Camera>();
        Camera main = Camera.main;
        if (main != null)
        {
            cam.CopyFrom(main);
            Component ppl = main.GetComponent("PostProcessLayer");
            if (ppl != null) CopyComponent(ppl, cg);
        }
        cam.nearClipPlane = 0.2f; cam.farClipPlane = 4000f;
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
        q.name = "Overlay";
        q.transform.SetParent(cg.transform, false);
        q.transform.localPosition = new Vector3(0, 0, 0.3f);
        overlayMat = new Material(Shader.Find("Sprites/Default"));
        overlay = q.GetComponent<Renderer>();
        overlay.sharedMaterial = overlayMat;

        GameObject sunGo = Find("Directional Light");
        sun = sunGo != null ? sunGo.GetComponent<Light>() : null;
        if (sun != null) { sunIntensity = sun.intensity; sunColor = sun.color; }
        ambient = RenderSettings.ambientLight;
        skyOriginal = RenderSettings.skybox;
        // 하늘이 저장 안 된 복사본이면(지난 녹화가 남긴 것) 같은 이름의 원본 재질을 쓴다
        if (skyOriginal != null && string.IsNullOrEmpty(AssetDatabase.GetAssetPath(skyOriginal)))
            foreach (string id in AssetDatabase.FindAssets(skyOriginal.name + " t:Material"))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(id));
                if (m != null && m.name == skyOriginal.name) { skyOriginal = m; break; }
            }
        if (skyOriginal != null) { skyClone = new Material(skyOriginal); RenderSettings.skybox = skyClone; }

        foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.DontSave;
        ready = true;
    }

    private static void CopyComponent(Component src, GameObject dst)
    {
        Component c = dst.AddComponent(src.GetType());
        EditorUtility.CopySerialized(src, c);
    }

    private static void AddFrac(string target, string set, float t0, Vector3 push, float speed, bool room)
    {
        GameObject g = Find(target);
        if (g == null) { Debug.LogWarning("[CineHOB] fracture target missing: " + target); return; }
        var f = new Frac { Target = target, Set = set, T0 = t0, Push = push, Speed = speed, Root = g.transform, RoomKeepFloor = room };
        var list = new List<Renderer>();
        float floorY = g.transform.position.y;
        foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true))
        {
            if (room && MonsterRoomBreak.Keep(r, r.bounds, floorY)) continue;
            list.Add(r);
        }
        f.Original = list.ToArray();
        fracs.Add(f);
    }

    private static void AddFx(string name, float t0, Func<float, Vector3> at, Color color, int count, float speed, float size, float life, float gravity, float radius)
    {
        var go = new GameObject("Fx_" + name);
        go.transform.SetParent(root, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ps.useAutoRandomSeed = false;
        ps.randomSeed = (uint)(name.GetHashCode() & 0x7fffffff);
        var main = ps.main;
        main.duration = 1f; main.loop = false; main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.3f, size * 0.7f);
        main.startColor = new Color(color.r, color.g, color.b, 0.55f);
        main.gravityModifier = gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = count + 10;
        var em = ps.emission;
        em.rateOverTime = 0;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = Mathf.Max(0.05f, radius);
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = grad;
        var sz = ps.sizeOverLifetime;
        sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 1.6f));
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Default-ParticleSystem.mat");
        fxs.Add(new Fx { Ps = ps, T0 = t0, At = at });
    }

    // ------------------------------------------------------------------ 시각 t의 모습

    private static Vector3 Pos(string actor, float t) => SamplePath(actors[actor], t);
    private static Vector3 SeekerHead() => actors["Seeker"].Root.position + Vector3.up * 1.75f;

    private static Vector3 RocketPos(float t)
    {
        float k = Mathf.Max(0f, t - 31f);
        return rocketBase + Vector3.up * (0.5f * 14f * k * k + (t > 30.8f ? Mathf.Sin(t * 60f) * 0.03f : 0f));
    }

    private static Vector3 SamplePath(Actor a, float t)
    {
        var p = a.Path;
        if (p.Count == 0) return a.Root.position;
        if (t <= p[0].t) return p[0].p;
        if (t >= p[p.Count - 1].t) return p[p.Count - 1].p;
        int i = 0;
        while (i < p.Count - 2 && t > p[i + 1].t) i++;
        if ((p[i + 1].p - p[i].p).sqrMagnitude < 1e-6f) return p[i].p; // 같은 자리 두 열쇠 = 멈춤
        float u = (t - p[i].t) / Mathf.Max(1e-4f, p[i + 1].t - p[i].t);
        // 거의 붙은 두 열쇠(같은 시각 순간이동)는 곡선을 만들지 않는다
        Vector3 p0 = i > 0 && p[i].t - p[i - 1].t > 0.05f && (p[i].p - p[i - 1].p).sqrMagnitude > 1e-6f ? p[i - 1].p : p[i].p;
        Vector3 p3 = i + 2 < p.Count && p[i + 2].t - p[i + 1].t > 0.05f && (p[i + 2].p - p[i + 1].p).sqrMagnitude > 1e-6f ? p[i + 2].p : p[i + 1].p;
        return CatmullRom(p0, p[i].p, p[i + 1].p, p3, u);
    }

    private static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float u)
    {
        float u2 = u * u, u3 = u2 * u;
        return 0.5f * (2f * p1 + (-p0 + p2) * u + (2f * p0 - 5f * p1 + 4f * p2 - p3) * u2 + (-p0 + 3f * p1 - 3f * p2 + p3) * u3);
    }

    private static float YawAt(Actor a, float t)
    {
        // 정해 둔 방향 구간(두 열쇠 사이)이 있으면 그것, 아니면 움직이는 방향(멈춰 있으면 마지막으로 움직인 방향)
        for (int i = 0; i + 1 < a.Yaw.Count; i += 2)
            if (t >= a.Yaw[i].t && t <= a.Yaw[i + 1].t) return Mathf.LerpAngle(a.Yaw[i].yaw, a.Yaw[i + 1].yaw, Mathf.InverseLerp(a.Yaw[i].t, a.Yaw[i + 1].t, t));
        for (float back = 0f; back < 30f; back += 0.25f)
        {
            float tt = t - back;
            Vector3 d = SamplePath(a, tt + 0.12f) - SamplePath(a, tt - 0.12f);
            d.y = 0f;
            if (d.sqrMagnitude > 0.0004f) return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            if (tt < (a.Path.Count > 0 ? a.Path[0].t : 0f)) break;
        }
        for (int i = a.Yaw.Count - 1; i >= 0; i--) if (a.Yaw[i].t <= t) return a.Yaw[i].yaw;
        return a.Root.eulerAngles.y;
    }

    private static bool VisibleAt(Actor a, float t)
    {
        foreach (var v in a.Visible) if (t >= v.a && t < v.b) return true;
        return false;
    }

    private static void PoseActor(Actor a, float t)
    {
        bool vis = VisibleAt(a, t);
        if (a.Root.gameObject.activeSelf != vis) a.Root.gameObject.SetActive(vis);
        if (!vis) return;
        if (a.Name != "Witch")
        {
            Vector3 p = SamplePath(a, t);
            if (a.Name == "Giant")
            {
                // 솟아오르기: 땅 밑 0.9배 키에서 3초 동안 올라온다(GiantPresenter와 같은 방식)
                float reveal = Mathf.Clamp01((t - 50.5f) / 3.0f);
                p -= Vector3.up * (1f - Mathf.SmoothStep(0f, 1f, reveal)) * GiantRules.Height * 0.9f;
            }
            // 땅에 발 붙이기: 경로 높이에서 1.2 m 위부터 아래로 4 m 안의 바닥(계단·광장 단·하늘 섬)
            if (a.Ground && t < a.GroundUntil && Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out RaycastHit hit, 4f, ~0, QueryTriggerInteraction.Ignore)) p.y = hit.point.y;
            a.Root.position = p;
            a.Root.rotation = Quaternion.Euler(0f, YawAt(a, t), 0f);
            a.Root.localScale = Vector3.one * a.Scale;
        }
        int k = -1;
        for (int i = 0; i < a.Anims.Count; i++) if (a.Anims[i].t <= t) k = i;
        if (k < 0) { a.Puppet.Pose(null, 0, null, 0, 0); return; }
        float Local(int idx) => ClipTime(a.Anims[idx], t);
        const float fade = 0.25f;
        float w = k > 0 ? Mathf.Clamp01((t - a.Anims[k].t) / fade) : 1f;
        a.Puppet.Pose(k > 0 ? a.Anims[k - 1].clip : null, k > 0 ? Local(k - 1) : 0f, a.Anims[k].clip, Local(k), w);
        if (a.Name == "Giant")
            foreach (Transform b in a.Root.GetComponentsInChildren<Transform>(true))
                if (b.name.StartsWith("Puddle_")) b.localScale = Vector3.zero; // 거대 괴물 발밑 웅덩이 뼈는 숨긴다(GiantPresenter와 같게)
    }

    private static float ClipTime((float t, AnimationClip clip, float speed, bool loop) key, float t)
    {
        float len = Mathf.Max(0.01f, key.clip.length);
        float local = Mathf.Max(0f, (t - key.t) * key.speed);
        return key.loop ? local % len : Mathf.Min(local, len - 0.001f);
    }

    private static void PoseFrac(Frac f, float t)
    {
        bool broken = t >= f.T0;
        foreach (Renderer r in f.Original) if (r != null) r.enabled = !broken;
        if (!broken) { if (f.Wrap != null) f.Wrap.SetActive(false); return; }
        if (f.Wrap == null)
        {
            var set = Resources.Load<FracturedModelSO>(FracturedModelSO.ResourceFolder + f.Set);
            if (set == null || set.Model == null) { Debug.LogWarning("[CineHOB] no fracture set " + f.Set); f.T0 = float.MaxValue; return; }
            f.Wrap = new GameObject("Frac_" + f.Set) { hideFlags = HideFlags.DontSave };
            Transform at = f.Root;
            // 건물 묶음(Building_Q4)은 모델 노드 자리를 쓴다(조각 모델은 원본 모델 노드 기준)
            Transform model = FindModelNode(f.Root, f.Set);
            if (model != null) at = model;
            f.Wrap.transform.SetPositionAndRotation(at.position, at.rotation);
            f.Wrap.transform.localScale = at.lossyScale;
            f.Model = (GameObject)UnityEngine.Object.Instantiate(set.Model, f.Wrap.transform, false);
            f.Model.hideFlags = HideFlags.DontSave;
            f.Clip = set.ClipFor(f.Model.transform.InverseTransformDirection(f.Push));
        }
        f.Wrap.SetActive(true);
        if (f.Clip != null) f.Clip.SampleAnimation(f.Model, Mathf.Clamp((t - f.T0) * f.Speed, 0f, f.Clip.length));
    }

    private static Transform FindModelNode(Transform root, string set)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            string n = t.name;
            int k = n.IndexOf(" (", StringComparison.Ordinal);
            if (k > 0) n = n.Substring(0, k);
            if (n == set) return t;
        }
        return null;
    }

    private static void PoseFx(Fx f, float t)
    {
        if (t < f.T0) { f.Ps.Clear(true); return; }
        f.Ps.transform.position = f.At(t);
        f.Ps.Simulate(Mathf.Min(t - f.T0, 12f), true, true, true);
    }

    // 0 = 보통, 1 = 마녀(보라 어둠), 2 = 노을
    private static void PoseLook(float t)
    {
        float dark = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(38f, 41.5f, t)) * (1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(68f, 74f, t)));
        float dusk = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(76f, 84f, t));
        Color purple = new Color(0.55f, 0.35f, 0.85f), orange = new Color(1f, 0.62f, 0.38f);
        if (sun != null)
        {
            sun.intensity = sunIntensity * Mathf.Lerp(1f, 0.35f, dark) * Mathf.Lerp(1f, 0.85f, dusk);
            sun.color = Color.Lerp(Color.Lerp(sunColor, purple, dark), orange, dusk);
        }
        RenderSettings.ambientLight = Color.Lerp(Color.Lerp(ambient, new Color(0.2f, 0.12f, 0.3f), dark), ambient * new Color(1f, 0.75f, 0.6f), dusk);
        if (skyClone != null && skyOriginal != null)
        {
            Color tint = Color.Lerp(Color.Lerp(Color.white, new Color(0.35f, 0.2f, 0.5f), dark), new Color(1f, 0.7f, 0.5f), dusk);
            foreach (string prop in new[] { "_Tint", "_SkyTint", "_TopColor", "_Color" })
                if (skyOriginal.HasProperty(prop))
                {
                    Color c0 = skyOriginal.GetColor(prop);
                    skyClone.SetColor(prop, c0 * tint);
                }
            if (skyOriginal.HasProperty("_Exposure")) skyClone.SetFloat("_Exposure", skyOriginal.GetFloat("_Exposure") * Mathf.Lerp(1f, 0.45f, dark));
        }
    }

    private static void RestoreLook()
    {
        if (sun != null) { sun.intensity = sunIntensity; sun.color = sunColor; }
        if (skyOriginal != null) RenderSettings.skybox = skyOriginal;
        if (ambient != default) RenderSettings.ambientLight = ambient;
        skyClone = null;
    }

    // ------------------------------------------------------------------ 카메라(샷)

    private struct Cam { public Vector3 Pos, Look; public float Fov, Shake; }

    private static float E(float a, float b, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t));
    private static Cam Move(float a, float b, float t, Vector3 p0, Vector3 p1, Vector3 l0, Vector3 l1, float f0, float f1, float shake = 0f)
    {
        float u = E(a, b, t);
        return new Cam { Pos = Vector3.Lerp(p0, p1, u), Look = Vector3.Lerp(l0, l1, u), Fov = Mathf.Lerp(f0, f1, u), Shake = shake };
    }

    private static Vector3 Fwd(string actor, float t)
    {
        float y = YawAt(actors[actor], t) * Mathf.Deg2Rad;
        return new Vector3(Mathf.Sin(y), 0, Mathf.Cos(y));
    }

    private static Cam Shot(float t)
    {
        Vector3 up = Vector3.up;
        if (t < 5f) return Move(0, 5, t, new Vector3(330, 100, 120), new Vector3(175, 50, 75), new Vector3(0, 18, 0), new Vector3(0, 6, 0), 45, 42);                     // 1 전경
        if (t < 8f) return Move(5, 8, t, new Vector3(31, 1.6f, 47.5f), new Vector3(29, 1.6f, 48.5f), new Vector3(22, 1f, 39), new Vector3(23, 1f, 39.5f), 42, 40);          // 2 상자
        if (t < 10f) { Vector3 c = Pos("Cookie_Basic", t); return Move(8, 10, t, new Vector3(8, 1.3f, -19), new Vector3(5.5f, 1.3f, -21), c + up, c + up, 45, 42); }  // 3 숨기
        if (t < 13f) return Move(10, 13, t, new Vector3(0, 0.6f, 21), new Vector3(0, 0.7f, 19.5f), new Vector3(0, 1.8f, 6), new Vector3(0, 1.6f, 10), 40, 38);                 // 4 술래 등장
        if (t < 16f) { Vector3 h = Pos("Seeker", t) + up * 1.6f; return Move(13, 16, t, new Vector3(1.4f, 1.5f, 14.6f), new Vector3(0.7f, 1.7f, 13.3f), h, h, 40, 34); } // 5 술래 얼굴
        if (t < 19f) { Vector3 c = Pos("Cookie_Bungeo", t); Vector3 f = Fwd("Cookie_Bungeo", t); return new Cam { Pos = c + f * 5.5f + up * 1.5f + Vector3.Cross(up, f) * 1.2f, Look = c - f * 4f + up * 1.6f, Fov = 48, Shake = 0.05f }; } // 6 도망
        if (t < 21f) { Vector3 m = (Pos("Cookie_Bungeo", t) + Pos("Seeker", t)) * 0.5f; return Move(19, 21, t, new Vector3(9, 1.3f, 40), new Vector3(11, 1.3f, 41.5f), m + up * 1.5f, m + up * 1.5f, 42, 40); } // 7 돌진
        if (t < 23f) { Vector3 h = SeekerHead(); return Move(21, 23, t, new Vector3(28.5f, 2.3f, 44.5f), new Vector3(27, 2.5f, 43.4f), (Pos("Cookie_Lemonade", t) + h) * 0.5f, h, 44, 38); } // 8 물풍선
        if (t < 25f) { Vector3 h = SeekerHead(); return new Cam { Pos = h + new Vector3(-0.6f, 0.2f, -1.2f), Look = Pos("Cookie_Macaron", t) + up * 1.2f, Fov = 55, Shake = 0.04f }; } // 9 술래 시점
        if (t < 28f) return Move(25, 28, t, new Vector3(10, 1.9f, -23), new Vector3(9, 1.9f, -24.5f), new Vector3(2, 1.4f, -26.5f), new Vector3(2.6f, 1.3f, -26), 42, 36); // 10 잡힘
        if (t < 31f) return Move(28, 31, t, new Vector3(39.5f, 0.6f, -6.5f), new Vector3(38.6f, 0.9f, -7.6f), rocketBase + up * 0.8f, rocketBase + up * 3.5f, 44, 40); // 11 로켓 탑승
        if (t < 34f) return new Cam { Pos = new Vector3(46, 1.6f, -1), Look = RocketPos(t) + up * 3f, Fov = 50, Shake = t > 30.8f ? 0.12f : 0f };                       // 12 발사
        if (t < 38f) return Move(34, 38, t, new Vector3(48, 150, 40), new Vector3(44, 158, 32), RocketPos(t), RocketPos(t), 55, 50);                                       // 13 하늘
        if (t < 42f) return Move(38, 42, t, new Vector3(12, 6, 32), new Vector3(10, 7, 27), new Vector3(0, 140, -340), new Vector3(0, 155, -340), 52, 50);                 // 14 마녀 등장
        if (t < 46f) { Vector3 h = WitchHead(); return Move(42, 46, t, h + new Vector3(25, -35, 300), h + new Vector3(12, -22, 215), h + new Vector3(0, -10, 0), h, 40, 34); }                         // 15 마녀 얼굴
        if (t < 50f) return Move(46, 50, t, new Vector3(45, 85, -110), new Vector3(35, 92, -125), new Vector3(0, 145, -340), new Vector3(0, 140, -340), 56, 56, t > 46.9f && t < 48.5f ? 0.25f : 0f); // 16 마녀 터짐
        if (t < 54f) return Move(50, 54, t, new Vector3(14, 0.6f, 14), new Vector3(11.5f, 0.9f, 11.5f), new Vector3(0, 5, 0), new Vector3(0, 11, 0), 50, 52, 0.18f * (1f - E(52.5f, 54f, t)) + 0.04f); // 17 솟아오름
        if (t < 57f) return Move(54, 57, t, new Vector3(23, 5, 24), new Vector3(21.5f, 5.5f, 22.5f), new Vector3(0, 7, 0), new Vector3(0, 6, 0), 44, 44, t > 55.0f && t < 56.2f ? 0.35f : 0.02f); // 18 밟기
        if (t < 61f) return Move(57, 61, t, new Vector3(40, 6, -26), new Vector3(37, 7, -29), new Vector3(0, 12, -46), new Vector3(0, 10, -50), 50, 48, t > 58.3f && t < 59.6f ? 0.2f : 0.02f); // 19 잼 공장 붕괴
        if (t < 62f) return new Cam { Pos = new Vector3(78, 5, 20), Look = new Vector3(58, 4, 0), Fov = 48, Shake = 0.15f };                                             // 20a 온실
        if (t < 63f) return new Cam { Pos = new Vector3(-36, 4, -16), Look = new Vector3(-55, 3, -33), Fov = 48, Shake = 0.15f };                                         // 20b 딸기 집
        if (t < 65f) { Vector3 c = Pos("Cookie_Bungeo", t); Vector3 f = Fwd("Cookie_Bungeo", t); return new Cam { Pos = c + f * 7f + up * 1.6f - Vector3.Cross(up, f) * 2f, Look = c - f * 6f + up * 2.5f, Fov = 50, Shake = 0.08f }; } // 20c 도망치는 쿠키들
        if (t < 70f) return Move(65, 70, t, new Vector3(3, 51, 186), new Vector3(2, 51.5f, 181), new Vector3(-6, 56, 135), new Vector3(-4, 57, 150), 50, 46, 0.06f);   // 21 하늘 섬 추격
        if (t < 76f)                                                                                                                                                         // 22 패러글라이더
        {
            Vector3 c = Pos("Cookie_Bungeo", t);
            if (t < 71f) return new Cam { Pos = c + new Vector3(-2.5f, 4f, -7f), Look = c + new Vector3(0, 1.2f, 8f), Fov = 50, Shake = 0.05f };
            Vector3 side = c + new Vector3(5, 1.5f, 9);
            Vector3 wide = c + new Vector3(10, 5, 18);
            float u = E(72f, 75.5f, t);
            return new Cam { Pos = Vector3.Lerp(side, wide, u), Look = c + up * (1.8f + 1.5f * u), Fov = 48 };
        }
        if (t < 79f) return Move(76, 79, t, new Vector3(48, 50.3f, 180), new Vector3(46.5f, 50.5f, 178.5f), new Vector3(38, 49.5f, 172), new Vector3(38, 50, 172), 46, 42); // 23a 호박 마차
        if (t < 82f) return Move(79, 82, t, new Vector3(40, 62, 232), new Vector3(120, 105, 320), new Vector3(0, 48, 190), new Vector3(0, 40, 200), 50, 52);              // 23b 멀어짐
        { Vector3 g = Pos("Cookie_Bungeo", t) + up * 2f; float u = E(82, 90, t); return new Cam { Pos = g + Vector3.Lerp(new Vector3(12, 4, 20), new Vector3(40, 16, 70), u), Look = g + Vector3.Lerp(Vector3.zero, new Vector3(0, 6, -40), u), Fov = 46 }; }       // 24 노을
    }

    private static Vector3 WitchHead()
    {
        if (witch != null)
            foreach (Transform b in witch.GetComponentsInChildren<Transform>(true)) if (b.name == "Head") return b.position;
        return new Vector3(0, 230, -330);
    }

    private static Color OverlayAt(float t)
    {
        // 9 섬광(하얗게), 16 마녀 터짐 순간 짧은 흰빛, 처음 0.6초 암전에서 밝아짐, 끝 86~90 암전(로고는 밖에서 얹는다)
        float white = 0f, black = 0f;
        if (t >= 23.55f && t < 25.5f) white = Mathf.Max(white, t < 23.65f ? 1f : Mathf.Clamp01(1f - (t - 23.65f) / 1.6f));
        if (t >= 47.0f && t < 47.8f) white = Mathf.Max(white, 0.8f * (1f - (t - 47f) / 0.8f));
        if (t >= 50.5f && t < 50.9f) white = Mathf.Max(white, 0.5f * (1f - (t - 50.5f) / 0.4f));
        black = Mathf.Max(black, 1f - Mathf.Clamp01(t / 0.6f));
        black = Mathf.Max(black, Mathf.Clamp01((t - 86f) / 2.5f) * 0.85f);
        if (white > 0f) return new Color(1f, 1f, 1f, white);
        return new Color(0f, 0f, 0f, black);
    }

    // ------------------------------------------------------------------ 한 프레임

    public static void Evaluate(float t)
    {
        Setup();
        foreach (Actor a in actors.Values) PoseActor(a, t);
        // 술래방 앞문: 술래가 나오기 직전에 열린다
        foreach (GameObject d in doors) if (d != null) d.SetActive(t < 10.2f);
        if (rocket != null) { rocket.position = RocketPos(t); rocket.gameObject.SetActive(t < 38.5f); }
        // 물풍선: 21.6초 손에서 떠나 22.3초 술래 머리에 터진다
        bool bv = t >= 21.6f && t < 22.3f;
        balloon.gameObject.SetActive(bv);
        if (bv)
        {
            float u = (t - 21.6f) / 0.7f;
            Vector3 a0 = Pos("Cookie_Lemonade", t) + Vector3.up * 1.7f, a1 = SeekerHead();
            balloon.position = Vector3.Lerp(a0, a1, u) + Vector3.up * Mathf.Sin(u * Mathf.PI) * 1.5f;
            balloon.rotation = Quaternion.Euler(u * 400f, u * 200f, 0);
            balloon.localScale = Vector3.one * 1.4f;
        }
        // 패러글라이더: 72.4초부터 붕어빵 소년 머리 위
        bool gv = t >= 72.3f;
        glider.gameObject.SetActive(gv);
        if (gv)
        {
            Transform c1 = actors["Cookie_Bungeo"].Root;
            glider.SetPositionAndRotation(c1.position + Vector3.up * 2.1f, c1.rotation);
            glider.localScale = Vector3.one * Mathf.SmoothStep(0.2f, 1f, Mathf.Clamp01((t - 72.3f) / 0.5f));
        }
        // 호박 마차: 하늘 섬에서 두 쿠키를 태우고 77.4초에 빛나며 사라진다
        bool cv = t >= 65f && t < 78.2f;
        carriage.gameObject.SetActive(cv);
        if (cv)
        {
            carriage.SetPositionAndRotation(new Vector3(38, 48, 172), Quaternion.Euler(0, 90, 0));
            carriage.localScale = Vector3.one * (t < 77.4f ? 1f : Mathf.Max(0.01f, 1f - (t - 77.4f) / 0.8f));
        }
        foreach (Frac f in fracs) PoseFrac(f, t);
        foreach (Fx f in fxs) PoseFx(f, t);
        PoseLook(t);

        Cam c = Shot(t);
        Vector3 shake = c.Shake > 0f ? new Vector3(Mathf.PerlinNoise(t * 9f, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, t * 9f) - 0.5f, 0f) * (2f * c.Shake) : Vector3.zero;
        cam.transform.position = c.Pos;
        cam.transform.rotation = Quaternion.LookRotation(c.Look - c.Pos, Vector3.up);
        cam.transform.position += cam.transform.rotation * shake;
        cam.fieldOfView = c.Fov;
        Color o = OverlayAt(t);
        overlay.enabled = o.a > 0.001f;
        overlayMat.color = o;
        float h = 2f * 0.3f * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.05f;
        overlay.transform.localScale = new Vector3(h * 16f / 9f * 1.4f, h, 1f);
    }

    // ------------------------------------------------------------------ 그리기·녹화

    public static string Still(float t, string path, int w = 1280, int h = 720)
    {
        Evaluate(t);
        var rt = RenderTexture.GetTemporary(w, h, 24);
        cam.targetTexture = rt;
        cam.aspect = (float)w / h;
        cam.Render();
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = null;
        RenderTexture.ReleaseTemporary(rt);
        System.IO.File.WriteAllBytes(path, tex.EncodeToJPG(88));
        UnityEngine.Object.DestroyImmediate(tex);
        return path;
    }

    private static MediaEncoder encoder;
    private static RenderTexture recRt;
    private static Texture2D recTex;
    private static int recFrame, recFrames, recFps;
    private static float recFrom;
    private static string recPath;
    public static string Status { get; private set; } = "idle";

    public static string StartRecord(string path, int w, int h, int fps, float from = 0f, float to = Duration)
    {
        if (encoder != null) return "busy " + Status;
        Setup();
        recPath = path; recFps = fps; recFrom = from;
        recFrames = Mathf.RoundToInt((to - from) * fps);
        recFrame = 0;
        recRt = new RenderTexture(w, h, 24);
        recTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var va = new VideoTrackAttributes { frameRate = new MediaRational(fps), width = (uint)w, height = (uint)h, includeAlpha = false, bitRateMode = VideoBitrateMode.High };
        encoder = new MediaEncoder(path, va);
        Status = "recording 0/" + recFrames;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        return Status;
    }

    private static void Tick()
    {
        if (encoder == null) { EditorApplication.update -= Tick; return; }
        try
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            while (recFrame < recFrames && sw.ElapsedMilliseconds < 400)
            {
                float t = recFrom + recFrame / (float)recFps;
                Evaluate(t);
                cam.targetTexture = recRt;
                cam.aspect = (float)recRt.width / recRt.height;
                cam.Render();
                RenderTexture.active = recRt;
                recTex.ReadPixels(new Rect(0, 0, recRt.width, recRt.height), 0, 0);
                recTex.Apply();
                RenderTexture.active = null;
                cam.targetTexture = null;
                encoder.AddFrame(recTex);
                recFrame++;
            }
            Status = "recording " + recFrame + "/" + recFrames;
            if (recFrame >= recFrames) Finish("done " + recPath);
        }
        catch (Exception e)
        {
            Finish("error " + e.Message);
            Debug.LogException(e);
        }
    }

    private static void Finish(string status)
    {
        EditorApplication.update -= Tick;
        encoder?.Dispose();
        encoder = null;
        if (recRt != null) { recRt.Release(); UnityEngine.Object.DestroyImmediate(recRt); recRt = null; }
        if (recTex != null) { UnityEngine.Object.DestroyImmediate(recTex); recTex = null; }
        RestoreLook();
        Status = status;
    }

    public static string Abort() { if (encoder != null) Finish("aborted"); return Status; }
}
