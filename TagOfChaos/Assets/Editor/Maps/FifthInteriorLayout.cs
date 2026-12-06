using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// 5번째 재료 건물 실내 배치(Request1009Plan.md §100.11 M3 · S5). 맵마다 배치표(데이터)만 다르고 놓는 방법은 같다(IInteriorLayout → WallLayout).
// 소품은 그 맵에 이미 있는 프리팹(없으면 같은 이름 FBX)을 쓴다. 높이(m)에 맞춰 크기를 정하고, 지정한 벽에 등을 붙이고 바닥에 앉힌다.
// 문에서 가운데(재료 받침)까지 통로 폭 5.2 m와 받침 둘레 반지름 2.4 m는 비워 둔다(검사해서 겹치면 로그).
public interface IInteriorLayout
{
    string Map { get; }
    IEnumerable<InteriorItem> Items { get; }
}

public enum Wall { Back, West, East, FrontWest, FrontEast, Upper, OnTop }   // Back = 뒤(−Z), Front = 문 쪽(+Z), West = −X, East = +X, Upper = 2층, OnTop = 바로 앞 소품 위(Along = 옆으로 비킴 m)

public readonly struct InteriorItem
{
    public readonly string Name; public readonly Wall Wall; public readonly float Along; public readonly float Height; public readonly float Yaw; public readonly float Lift;
    public InteriorItem(string name, Wall wall, float along, float height, float yaw = 0f, float lift = 0f) { Name = name; Wall = wall; Along = along; Height = height; Yaw = yaw; Lift = lift; }
}

public sealed class WallLayout : IInteriorLayout
{
    public string Map { get; }
    public IEnumerable<InteriorItem> Items { get; }
    public WallLayout(string map, params InteriorItem[] items) { Map = map; Items = items; }
}

public static class FifthInteriorLayout
{
    public const string PropsName = "Interior_Props";
    public const float ClearSocket = 2.4f, Margin = 0.15f;

    // 맵마다 배치표(데이터)
    public static readonly IInteriorLayout[] Layouts =
    {
        // 천상의 빵집 버터 공장(복층): 1층 = 버터 만드는 곳(통·보일러·오븐·작업대·선반), 2층 = 창고(포대·상자·케이크 진열·의자)
        new WallLayout("HeavenOfBakery",
            new InteriorItem("HOB_BrassBoiler", Wall.Back, 0.40f, 4.2f),     // Request1206: 0.20 → 0.40 — 서쪽 선반(JamShelf)과 겹치지 않게(넓힌 실내)
            new InteriorItem("HOB_BrickOven", Wall.Back, 0.62f, 3.4f),
            new InteriorItem("HOB_Barrel", Wall.Back, 0.92f, 1.5f),
            new InteriorItem("HOB_JamShelf", Wall.West, 0.15f, 3.2f),        // Request1206: 0.25/0.62에서 두 선반이 0.6 m 겹쳐 뒷판이 z-fighting
            new InteriorItem("HOB_AlmondShelf", Wall.West, 0.75f, 3.2f),
            new InteriorItem("HOB_WorkTable", Wall.East, 0.45f, 1.2f),   // 예전 FrontWest — 서쪽에 계단이 있어 문틀 안에 놓여 입구를 막았다(사용자 보고)
            new InteriorItem("HOB_Barrel", Wall.East, 0.85f, 1.5f),
            new InteriorItem("HOB_FlourSack", Wall.FrontEast, 0.9f, 1.1f),
            new InteriorItem("HOB_Crate", Wall.Upper, 0.10f, 1.3f),
            new InteriorItem("HOB_Sack", Wall.Upper, 0.25f, 1.1f),
            new InteriorItem("HOB_CakeStand", Wall.Upper, 0.45f, 1.6f),
            new InteriorItem("HOB_Bench", Wall.Upper, 0.65f, 1.0f),
            new InteriorItem("HOB_FruitCrateFull", Wall.Upper, 0.85f, 1.2f)),
        // 저주 카니발 전구 공방: 나무 상자·통, 의자, 팝콘 수레, 깃발 줄, 화분
        new WallLayout("CursedCandyCarnival",
            new InteriorItem("MO_CrateBarrel", Wall.Back, 0.12f, 1.8f),
            new InteriorItem("ITEM_LightBulb", Wall.OnTop, 0f, 0.7f),
            new InteriorItem("MO_Popcorn", Wall.Back, 0.85f, 2.6f),
            new InteriorItem("MO_Bench", Wall.West, 0.45f, 1.0f),
            new InteriorItem("MO_CrateBarrel", Wall.East, 0.30f, 1.8f),
            new InteriorItem("ITEM_LightBulb", Wall.OnTop, 0f, 0.7f),
            new InteriorItem("MO_Planter", Wall.FrontWest, 0.2f, 1.2f),
            new InteriorItem("MO_Planter", Wall.FrontEast, 0.8f, 1.2f),
            new InteriorItem("MO_CrateBarrel", Wall.East, 0.75f, 1.8f),
            new InteriorItem("ITEM_LightBulb", Wall.OnTop, -0.3f, 0.7f),
            new InteriorItem("ITEM_LightBulb", Wall.OnTop, 0.5f, 0.6f),
            new InteriorItem("MO_CottonCandy", Wall.FrontWest, 0.85f, 2.2f)),   // 가로등은 맵 조명 규칙(MapLighting/CUR_Lights)이 있어 실내엔 솜사탕
        // 초콜릿 공장 캐러멜 공장: 공장 기계, 초콜릿 선반, 관, 포대·카카오 상자, 수레
        new WallLayout("ChocolateFactory",
            new InteriorItem("CHO_FactoryMachine", Wall.Back, 0.5f, 4.2f),
            new InteriorItem("CHO_ChocoShelf", Wall.West, 0.25f, 3.2f, 180f),
            new InteriorItem("CHO_ChocoShelf", Wall.West, 0.70f, 3.2f, 180f),
            new InteriorItem("CHO_Pipe", Wall.East, 0.20f, 3.4f),
            new InteriorItem("CHO_IngredientSack", Wall.East, 0.55f, 1.2f),
            new InteriorItem("CHO_CacaoCrate", Wall.East, 0.80f, 1.2f),
            new InteriorItem("CHO_Cart", Wall.FrontEast, 0.85f, 1.6f),
            new InteriorItem("CHO_Crate", Wall.FrontWest, 0.15f, 1.2f)),
    };

    public static IInteriorLayout For(string map) => Layouts.FirstOrDefault(l => l.Map == map);

    [MenuItem("Tools/TagOfChaos/Maps/Fifth Buildings/Apply Interior Layouts")]
    public static void Menu() => Debug.Log(ApplyAll());

    public static string ApplyAll() => string.Join(" | ", MeshyBuildingSetup.Maps.Select(m => Apply(m)));

    public static string Apply(string map)
    {
        IInteriorLayout layout = For(map);
        string path = MeshyBuildingSetup.PrefabPath(map);
        if (layout == null || AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return map + ": skip";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            string note = Place(root, layout);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            return map + ": " + note;
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    // 맵에 풀어 놓은 사본(프리팹 연결 없음)에도 같은 배치를 다시 놓는다 — Interior_Props의 부모 = 건물 뿌리
    public static string ApplyScene(string map)
    {
        IInteriorLayout layout = For(map);
        var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene($"Assets/Scenes/Maps/{map}.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
        Transform props = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t => t.name == PropsName);
        if (layout == null || props == null) return map + ": no scene copy";
        // 프리팹 인스턴스(카니발·초콜릿)는 프리팹 쪽 배치(Apply)를 그대로 받는다 — 여기서 다시 놓으면 인스턴스 자식은 지워지지 않아
        // 같은 소품이 한 벌 더 생겼다(Request1206 에디터 단계).
        if (PrefabUtility.IsPartOfPrefabInstance(props)) return map + ": prefab instance (uses the prefab layout)";
        string note = Place(props.parent.gameObject, layout);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        return map + " scene: " + note;
    }

    private static string Place(GameObject root, IInteriorLayout layout)
    {
        Transform old = root.transform.Find(PropsName);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var props = new GameObject(PropsName).transform; props.SetParent(root.transform, false);
        Room room = Room.Of(root.transform);
        int placed = 0, missing = 0, blocked = 0;
        Bounds last = new Bounds();
        foreach (InteriorItem it in layout.Items)
        {
            GameObject src = Find(it.Name);
            if (src == null) { missing++; continue; }
            var g = (GameObject)PrefabUtility.InstantiatePrefab(src, props);
            g.transform.localRotation = Quaternion.Euler(0f, Facing(it.Wall) + it.Yaw, 0f);
            if (it.Wall == Wall.OnTop)
            {
                Bounds s0 = LocalBounds(g, root.transform);
                g.transform.localScale *= it.Height / Mathf.Max(0.05f, s0.size.y);
                s0 = LocalBounds(g, root.transform);
                Vector3 top = new Vector3(last.center.x + it.Along, last.max.y + it.Lift, last.center.z);
                g.transform.localPosition += top - new Vector3(s0.center.x, s0.min.y, s0.center.z);
                placed++;
                continue;
            }
            Bounds b = LocalBounds(g, root.transform);
            // 벽에 옆면이 붙어 있으면(벽과 수직인 길이가 더 길면) 90° 돌려 넓은 면이 방을 보게
            bool alongX = it.Wall == Wall.Back || it.Wall == Wall.FrontWest || it.Wall == Wall.FrontEast;
            float normalExt = alongX ? b.size.z : b.size.x, wallExt = alongX ? b.size.x : b.size.z;
            if (it.Wall != Wall.Upper && normalExt > wallExt * 1.15f) { g.transform.Rotate(0f, 90f, 0f, Space.Self); b = LocalBounds(g, root.transform); }
            float k = it.Height / Mathf.Max(0.05f, b.size.y);
            g.transform.localScale *= k;
            b = LocalBounds(g, root.transform);
            Vector3 at = room.Anchor(it, b);
            g.transform.localPosition += at - new Vector3(b.center.x, b.min.y, b.center.z);
            Bounds placedB = LocalBounds(g, root.transform);
            last = placedB;
            if (room.Blocks(placedB)) blocked++;
            GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            if (it.Name.Contains("Lamp") && g.GetComponentInChildren<Light>(true) == null)   // 실내 가로등도 빛(맵 규칙: 가로등마다 빛)
            {
                var l = new GameObject("LampLight").AddComponent<Light>(); l.transform.SetParent(g.transform, false);
                l.transform.position = new Vector3(placedB.center.x, placedB.max.y - 0.4f, placedB.center.z);
                l.transform.position = root.transform.TransformPoint(l.transform.position);
                l.type = LightType.Point; l.range = 8f; l.intensity = 1.2f; l.color = new Color(1f, 0.85f, 0.55f); l.shadows = LightShadows.None;
            }
            placed++;
        }
        return $"placed {placed}, missing {missing}, in walkway {blocked}";
    }

    private static float Facing(Wall w) => w == Wall.Back || w == Wall.Upper ? 0f : w == Wall.West || w == Wall.FrontWest ? 90f : -90f;   // 등을 벽에 대고 방 안을 본다

    private static GameObject Find(string name)
    {
        foreach (string type in new[] { "t:Prefab", "t:Model" })
            foreach (string g in AssetDatabase.FindAssets(name + " " + type))
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                if (System.IO.Path.GetFileNameWithoutExtension(p) == name) return AssetDatabase.LoadAssetAtPath<GameObject>(p);
            }
        return null;
    }

    private static Bounds LocalBounds(GameObject g, Transform space)
    {
        bool any = false; Bounds b = new Bounds();
        foreach (Renderer r in g.GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer) continue;
            Bounds w = r.bounds;
            foreach (Vector3 c in Corners(w))
            {
                Vector3 l = space.InverseTransformPoint(c);
                if (!any) { b = new Bounds(l, Vector3.zero); any = true; } else b.Encapsulate(l);
            }
        }
        return b;
    }

    private static IEnumerable<Vector3> Corners(Bounds b)
    {
        for (int i = 0; i < 8; i++) yield return new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
    }

    // 방 크기(건물 로컬): 실내 메시 경계, 2층 바닥(있으면), 계단 자리, 문 통로·받침.
    private sealed class Room
    {
        public Bounds Box; public float Floor; public float Upper = -1f; public Bounds Stairs; public bool HasStairs; public Vector3 Socket;

        public static Room Of(Transform root)
        {
            var r = new Room();
            foreach (Renderer x in root.GetComponentsInChildren<Renderer>())
                if (x.name.EndsWith("_Interior")) { r.Box = LocalBounds(x.gameObject, root); }
            r.Floor = r.Box.min.y;
            foreach (Transform t in root.GetComponentsInChildren<Transform>())
            {
                if (t.name.StartsWith("Socket_Pos")) r.Socket = root.InverseTransformPoint(t.position);
                if (t.name.StartsWith("STAIRS_Pos") && t.childCount > 0) { r.Stairs = LocalBounds(t.gameObject, root); r.HasStairs = true; }
                if (t.name.EndsWith("_Stairs") && t.GetComponent<Renderer>() != null) { r.Stairs = LocalBounds(t.gameObject, root); r.HasStairs = true; }   // §100.18 실내 나무 계단
            }
            if (r.HasStairs) r.Upper = r.Floor + 6.43f;
            return r;
        }

        // 2층·계단이 있으면 1층 서/동 벽 중 계단 반대쪽만 쓴다.
        private float WestEdge => HasStairs && Stairs.center.x < Box.center.x ? Stairs.max.x + 0.3f : Box.min.x;
        private float EastEdge => HasStairs && Stairs.center.x > Box.center.x ? Stairs.min.x - 0.3f : Box.max.x;

        public Vector3 Anchor(InteriorItem it, Bounds b)
        {
            float y = (it.Wall == Wall.Upper ? Upper : Floor) + it.Lift;
            float x0 = WestEdge, x1 = EastEdge, z0 = Box.min.z, z1 = Box.max.z;
            float hx = b.extents.x, hz = b.extents.z;
            switch (it.Wall)
            {
                case Wall.Back: return new Vector3(Mathf.Lerp(x0 + hx + Margin, x1 - hx - Margin, it.Along), y, z0 + hz + Margin);
                case Wall.Upper:   // 2층: 계단 반대쪽 벽(서/동) 따라
                {
                    bool west = !(HasStairs && Stairs.center.x < Box.center.x);
                    float x = west ? Box.min.x + hx + Margin : Box.max.x - hx - Margin;
                    return new Vector3(x, y, Mathf.Lerp(z0 + hz + Margin, z1 - hz - Margin, it.Along));
                }
                case Wall.West: return new Vector3(x0 + hx + Margin, y, Mathf.Lerp(z0 + hz + Margin, z1 - hz - Margin - 3f, it.Along));
                case Wall.East: return new Vector3(x1 - hx - Margin, y, Mathf.Lerp(z0 + hz + Margin, z1 - hz - Margin - 3f, it.Along));
                case Wall.FrontWest:
                    if (x0 + hx + Margin > -2.6f - hx - 0.2f) return Anchor(new InteriorItem(it.Name, Wall.East, it.Along, it.Height, it.Yaw, it.Lift), b);   // 계단 때문에 자리가 없다 — 문틀에 놓지 않고 옆벽으로
                    return new Vector3(Mathf.Lerp(x0 + hx + Margin, -2.6f - hx - 0.2f, it.Along), y, z1 - hz - Margin);
                default:
                    if (2.6f + hx + 0.2f > x1 - hx - Margin) return Anchor(new InteriorItem(it.Name, Wall.West, it.Along, it.Height, it.Yaw, it.Lift), b);
                    return new Vector3(Mathf.Lerp(2.6f + hx + 0.2f, x1 - hx - Margin, it.Along), y, z1 - hz - Margin);
            }
        }

        // 문 → 받침 통로(폭 5.2 m) 또는 받침 둘레에 걸리는지
        public bool Blocks(Bounds b)
        {
            if (b.min.y > Floor + 3f) return false;
            bool walkway = b.max.x > -2.6f && b.min.x < 2.6f && b.max.z > Socket.z && b.min.z < Box.max.z;
            Vector2 c = new Vector2(Mathf.Clamp(Socket.x, b.min.x, b.max.x) - Socket.x, Mathf.Clamp(Socket.z, b.min.z, b.max.z) - Socket.z);
            return walkway || c.magnitude < ClearSocket;
        }
    }
}
