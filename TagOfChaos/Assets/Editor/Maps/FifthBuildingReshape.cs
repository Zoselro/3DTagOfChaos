using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 5번째 재료 건물(B5) 고치기(Request1202Plan.md §5 Request1206). 프리팹 만들기(MeshyBuildingSetup.Build)와 맵에 풀어 놓은 사본(메뉴) 모두 같은 함수를 쓴다.
//  1) 문 통로 끝 판·문지방 겹침(B5 3채 모두): 겉 메시 사본(B5_<맵>_DoorOpen)에서 문 통로 안쪽 끝을 막는 큰 판(문 쪽 법선, 렌더 전용 — 지나갈 수 있는 흰 판)을 지우고,
//     실내 바닥과 같은 높이로 겹치는 통로 바닥 띠를 실내 앞벽 선까지 잘라 낸다(z-fighting). 늘 FBX 원본에서 다시 만들어 몇 번 돌려도 같다.
//  2) 계단·실내(계단이 있는 B5만 — 지금은 빵집 버터 공장): 첫 디딤판을 뒤로 밀어(최대 기울기 MaxStairSlope) 계단 앞에 빈 바닥을 만들고,
//     실내를 동쪽(+X)으로 넓힌다. 넓히는 폭은 겉 껍데기까지 실제 여유(벽 두께 + 여유 빼고)로 줄인다 — 벽이 겉으로 뚫고 나오지 않게.
public static class FifthBuildingReshape
{
    public const string DoorOpenSuffix = "_DoorOpen";
    public const string ReshapeSuffix = "_Reshaped";
    public const string Folder = MeshyBuildingSetup.ShellCutFolder;

    // 문 통로 끝 판: 문 쪽 법선, 넓이 CapMinArea 이상, 문 구멍 폭·높이 안, 실내 앞벽 안쪽 CapInside m ~ 문짝 사이
    public const float CapMinArea = 4f, AxisDot = 0.99f, CapInside = 0.5f, OpeningSlack = 0.3f, FloorTolerance = 0.01f, DoorReach = 1.2f;

    // 실내·계단(사용자 결정 2026-12-06: 동쪽 약 2.5 m, 첫 디딤판 2.3 m 뒤·30°)
    public const float EastGrowTarget = 2.5f, WallThickness = 0.3f, ShellMargin = 0.1f, EdgeBand = 0.5f;
    public const float StairPushTarget = 2.3f, MaxStairSlope = 30f;
    public const float ClearanceStep = 0.25f;

    // 문 구멍(건물 뿌리 로컬). Thin = 문 두께 축(0 = x, 2 = z), d(p) = (p[Thin] − Boundary) × Outward: 음수 = 실내 안
    public readonly struct DoorFrame
    {
        public readonly int Thin, Across;
        public readonly float DoorThin, OpenMin, OpenMax, YMin, YMax, Boundary, Outward, FloorY;
        public DoorFrame(int thin, float doorThin, float openMin, float openMax, float yMin, float yMax, float boundary, float outward, float floorY)
        {
            Thin = thin; Across = thin == 0 ? 2 : 0; DoorThin = doorThin; OpenMin = openMin; OpenMax = openMax;
            YMin = yMin; YMax = yMax; Boundary = boundary; Outward = outward; FloorY = floorY;
        }
        public float Depth(Vector3 p) => (p[Thin] - Boundary) * Outward;
        public bool InOpening(Vector3 p) => p[Across] >= OpenMin - OpeningSlack && p[Across] <= OpenMax + OpeningSlack;
    }

    // ---------------------------------------------------------------- 메뉴(맵 씬의 사본)

    [MenuItem("Tools/TagOfChaos/Maps/Fifth Buildings: Doorway Cap + Stairs & Interior (Scenes)")]
    public static void SceneMenu() => Debug.Log(ApplyScenes());

    public static string ApplyScenes()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "[FifthBuildingReshape] stop Play Mode first";
        var report = new List<string>();
        foreach (string map in MeshyBuildingSetup.Maps)
        {
            var scene = EditorSceneManager.OpenScene($"Assets/Scenes/Maps/{map}.unity", OpenSceneMode.Single);
            foreach (Transform root in BuildingRoots(scene, map)) report.Add($"{map}: {Apply(root, map)}");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets();
        foreach (string map in MeshyBuildingSetup.Maps) report.Add(FifthInteriorLayout.ApplyScene(map));   // 넓힌 실내·바뀐 배치표로 소품을 다시 놓는다
        return "[FifthBuildingReshape] " + string.Join(" | ", report);
    }

    // 씬의 B5 뿌리(이름 B5_<맵>, 자식 Model)
    public static IEnumerable<Transform> BuildingRoots(UnityEngine.SceneManagement.Scene scene, string map) =>
        scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Where(t => t.name == "B5_" + map && t.Find("Model") != null).ToList();

    // ---------------------------------------------------------------- 한 건물

    public static string Apply(Transform root, string map)
    {
        string door = CutDoorway(root, map);
        string sides = DoorLeafOutwardOnly.Apply(root);   // §5.5: 계단 쪽 문짝은 바깥으로만(계단 줄 방향만 보므로 계단 밀기 전후 같다)
        string shape = Reshape(root, map);
        return door + "; " + shape + "; " + sides;
    }

    public static string FbxPath(string map) => $"{MeshyBuildingSetup.Root}/{map}/B5_{map}.fbx";

    private static MeshFilter Find(Transform root, System.Func<MeshFilter, bool> match) =>
        root.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(m => m.sharedMesh != null && m.GetComponent<MeshRenderer>() != null && match(m));

    private static Mesh Original(Mesh current, string map)
    {
        if (current == null) return null;
        string name = current.name;
        foreach (string suffix in new[] { DoorOpenSuffix, ReshapeSuffix }) if (name.EndsWith(suffix)) name = name.Substring(0, name.Length - suffix.Length);
        Mesh orig = MeshEditKit.SubMeshAsset(FbxPath(map), name);
        return orig != null ? orig : current;
    }

    // 메시 경계 → 건물 뿌리 로컬 경계
    public static Bounds BoundsInRoot(Transform root, Transform t, Bounds local)
    {
        Matrix4x4 m = root.worldToLocalMatrix * t.localToWorldMatrix;
        Bounds b = new Bounds(m.MultiplyPoint3x4(local.center), Vector3.zero);
        for (int i = 0; i < 8; i++)
            b.Encapsulate(m.MultiplyPoint3x4(local.center + Vector3.Scale(local.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1))));
        return b;
    }

    public static bool RoomBounds(Transform root, out Bounds room)
    {
        room = default;
        MeshFilter interior = Find(root, m => m.name.EndsWith("_Interior"));
        if (interior == null) return false;
        room = BoundsInRoot(root, interior.transform, interior.sharedMesh.bounds);
        return true;
    }

    // 닫힌 문짝 상자(Leaf_*) → 문 구멍(물리 경계가 아니라 상자 값으로 — 프리팹을 만드는 중에도 같은 값)
    public static bool TryFrame(Transform root, out DoorFrame frame)
    {
        frame = default;
        if (!RoomBounds(root, out Bounds room)) return false;
        bool any = false; Bounds door = default;
        foreach (InteractableDoor d in root.GetComponentsInChildren<InteractableDoor>(true))
            foreach (BoxCollider box in d.GetComponentsInChildren<BoxCollider>(true))
            {
                if (!box.name.StartsWith("Leaf_")) continue;
                Bounds b = BoundsInRoot(root, box.transform, new Bounds(box.center, box.size));
                if (!any) { door = b; any = true; } else door.Encapsulate(b);
            }
        if (!any) return false;
        int thin = door.size.x < door.size.z ? 0 : 2, across = thin == 0 ? 2 : 0;
        float outward = door.center[thin] > room.center[thin] ? 1f : -1f;
        float boundary = outward > 0f ? room.max[thin] : room.min[thin];
        frame = new DoorFrame(thin, door.center[thin], door.min[across], door.max[across], door.min.y, door.max.y, boundary, outward, room.min.y);
        return true;
    }

    // ---------------------------------------------------------------- 1) 문 통로 끝 판·문지방

    public static string CutDoorway(Transform root, string map)
    {
        MeshFilter shell = Find(root, m => m.name == "B5_" + map);
        if (shell == null) return "door: no exterior";
        if (!TryFrame(root, out DoorFrame frame)) return "door: no door frame";
        Mesh src = Original(shell.sharedMesh, map);
        Matrix4x4 toRoot = root.worldToLocalMatrix * shell.transform.localToWorldMatrix;
        Mesh cut = CutDoorwayMesh(src, toRoot, frame, src.name + DoorOpenSuffix, out int caps, out int floor);
        if (cut == null) return "door: nothing to cut";
        shell.sharedMesh = MeshEditKit.Save(cut, $"{Folder}/{src.name}{DoorOpenSuffix}.asset");
        EditorUtility.SetDirty(shell);
        return $"door cap tris {caps}, threshold tris {floor}";
    }

    // 순수 계산(시험): 통로 끝 판을 지우고, 실내 바닥과 겹치는 통로 바닥 꼭짓점을 실내 앞벽 선(Boundary)으로 당긴다. 바뀐 것이 없으면 null.
    public static Mesh CutDoorwayMesh(Mesh src, Matrix4x4 meshToRoot, DoorFrame f, string name, out int caps, out int floor)
    {
        caps = 0; floor = 0;
        var edit = new MeshEdit(src);
        Matrix4x4 back = meshToRoot.inverse;
        float doorDepth = (f.DoorThin - f.Boundary) * f.Outward;   // 문짝 가운데의 d
        for (int s = 0; s < edit.SubMeshCount; s++)
        {
            List<int> tris = edit.Triangles(s);
            var keep = new List<int>(tris.Count);
            for (int i = 0; i < tris.Count; i += 3)
            {
                int i0 = tris[i], i1 = tris[i + 1], i2 = tris[i + 2];
                Vector3 a = meshToRoot.MultiplyPoint3x4(edit.Position(i0)), b = meshToRoot.MultiplyPoint3x4(edit.Position(i1)), c = meshToRoot.MultiplyPoint3x4(edit.Position(i2));
                Vector3 n = MeshEditKit.Normal(a, b, c), centre = (a + b + c) / 3f;
                float area = MeshEditKit.Area(a, b, c), depth = f.Depth(centre);
                bool cap = Mathf.Abs(n[f.Thin]) > AxisDot && area >= CapMinArea && f.InOpening(centre)
                    && centre.y >= f.YMin - 0.1f && centre.y <= f.YMax + OpeningSlack && depth >= -CapInside && depth <= doorDepth + 0.1f;
                if (cap) { caps++; continue; }
                bool flat = n.y > AxisDot && Mathf.Abs(a.y - f.FloorY) <= FloorTolerance && Mathf.Abs(b.y - f.FloorY) <= FloorTolerance && Mathf.Abs(c.y - f.FloorY) <= FloorTolerance;
                bool threshold = flat && f.InOpening(centre) && depth >= -2f * CapInside && depth <= doorDepth + DoorReach
                    && (f.Depth(a) < -0.0005f || f.Depth(b) < -0.0005f || f.Depth(c) < -0.0005f);
                if (threshold)
                {
                    int[] idx = { i0, i1, i2 };
                    Vector3[] p = { a, b, c };
                    for (int k = 0; k < 3; k++)
                    {
                        if (f.Depth(p[k]) >= -0.0005f) continue;
                        p[k][f.Thin] = f.Boundary;
                        idx[k] = edit.Duplicate(idx[k]);
                        edit.SetPosition(idx[k], back.MultiplyPoint3x4(p[k]));
                    }
                    floor++;
                    if (MeshEditKit.Area(p[0], p[1], p[2]) < 1e-6f) continue;   // 통째로 실내 안이던 조각
                    keep.Add(idx[0]); keep.Add(idx[1]); keep.Add(idx[2]);
                    continue;
                }
                keep.Add(i0); keep.Add(i1); keep.Add(i2);
            }
            tris.Clear(); tris.AddRange(keep);
        }
        return caps == 0 && floor == 0 ? null : edit.ToMesh(name);
    }

    // ---------------------------------------------------------------- 2) 계단·실내

    public static BoxCollider StairBox(Transform root, string suffix) =>
        root.GetComponentsInChildren<BoxCollider>(true).FirstOrDefault(b => b.name.StartsWith("COL_BOX_") && b.name.EndsWith(suffix));

    // 계단 상자 윗면 가운데 줄의 두 끝(뿌리 로컬): 높은 끝·낮은 끝(발치)
    public static void StairLine(BoxCollider box, Transform root, out Vector3 top, out Vector3 foot)
    {
        Matrix4x4 m = root.worldToLocalMatrix * box.transform.localToWorldMatrix;
        Vector3 a = m.MultiplyPoint3x4(box.center + new Vector3(0f, box.size.y / 2f, box.size.z / 2f));
        Vector3 b = m.MultiplyPoint3x4(box.center + new Vector3(0f, box.size.y / 2f, -box.size.z / 2f));
        top = a.y >= b.y ? a : b; foot = a.y >= b.y ? b : a;
    }

    // 미는 길이(순수 계산 — 시험): 목표와 기울기 한계 중 작은 값
    public static float StairPush(float rise, float run, float target, float maxSlopeDeg) =>
        Mathf.Clamp(Mathf.Min(target, run - rise / Mathf.Tan(maxSlopeDeg * Mathf.Deg2Rad)), 0f, Mathf.Max(0f, run - 0.5f));

    // 계단 줄 위의 점 옮기기(순수 계산 — 시험): 높은 끝은 그대로, 발치 쪽으로 갈수록 push만큼 뒤로(발치 너머는 push 그대로)
    public static Vector3 PushAlongStairs(Vector3 p, Vector3 top, Vector3 dirToFoot, float run, float push)
    {
        float s = Vector3.Dot(new Vector3(p.x - top.x, 0f, p.z - top.z), dirToFoot);
        if (s <= 0f) return p;
        float s2 = s <= run ? s * (run - push) / run : s - push;
        return p + dirToFoot * (s2 - s);
    }

    // 넓히는 폭(순수 계산 — 시험): 겉 껍데기까지 여유에서 벽 두께·여유를 빼고 목표 이하로
    public static float EastGrow(float clearance, float target) => Mathf.Clamp(Mathf.Min(target, clearance - WallThickness - ShellMargin), 0f, target);

    public static string Reshape(Transform root, string map)
    {
        MeshFilter interior = Find(root, m => m.name.EndsWith("_Interior"));
        MeshFilter stairs = Find(root, m => m.name.EndsWith("_Stairs"));
        BoxCollider stairBox = StairBox(root, "_Stairs"), railBox = StairBox(root, "_StairsRail");
        if (interior == null || stairs == null || stairBox == null) return "stairs: different structure (no indoor stairs) — skipped";
        if (interior.sharedMesh.name.EndsWith(ReshapeSuffix)) return "stairs: already reshaped";
        RoomBounds(root, out Bounds room);

        // 동쪽 넓히기
        float clearance = EastClearance(root, map, room);
        float dx = EastGrow(clearance, EastGrowTarget);
        float edge = room.max.x - EdgeBand;
        System.Func<Vector3, Vector3> east = p => p.x > edge ? p + Vector3.right * dx : p;
        // 계단 밀기(넓히기 전 줄로 잰다 — 계단은 서쪽이라 넓히기와 겹치지 않는다)
        StairLine(stairBox, root, out Vector3 top, out Vector3 foot);
        Vector3 toFoot = new Vector3(foot.x - top.x, 0f, foot.z - top.z);
        float run = toFoot.magnitude, rise = top.y - foot.y;
        toFoot /= Mathf.Max(1e-4f, run);
        float push = StairPush(rise, run, StairPushTarget, MaxStairSlope);
        System.Func<Vector3, Vector3> stair = p => PushAlongStairs(p, top, toFoot, run, push);

        Mesh srcInt = Original(interior.sharedMesh, map);
        interior.sharedMesh = MeshEditKit.Save(MapMesh(srcInt, interior.transform, root, east, srcInt.name + ReshapeSuffix), $"{Folder}/{srcInt.name}{ReshapeSuffix}.asset");
        Mesh srcStairs = Original(stairs.sharedMesh, map);
        stairs.sharedMesh = MeshEditKit.Save(MapMesh(srcStairs, stairs.transform, root, stair, srcStairs.name + ReshapeSuffix), $"{Folder}/{srcStairs.name}{ReshapeSuffix}.asset");
        EditorUtility.SetDirty(interior); EditorUtility.SetDirty(stairs);

        int boxes = 0;
        foreach (BoxCollider box in root.GetComponentsInChildren<BoxCollider>(true))
        {
            if (!box.name.StartsWith("COL_BOX_") || box.name.Contains("Stairs") || box.name.EndsWith("_Ramp")) continue;
            Bounds b = BoundsInRoot(root, box.transform, new Bounds(box.center, box.size));
            if (b.center.z < room.min.z - 0.6f || b.center.z > room.max.z + 0.6f || b.center.y < room.min.y - 1f || b.center.y > room.max.y + 1f) continue;
            if (RemapBox(box, root, east)) { boxes++; EditorUtility.SetDirty(box); }
        }
        RemapSlopeBox(stairBox, root, stair);
        if (railBox != null) RemapSlopeBox(railBox, root, stair);
        EditorUtility.SetDirty(stairBox.transform);
        if (railBox != null) EditorUtility.SetDirty(railBox.transform);

        float slope = Mathf.Atan2(rise, run - push) * Mathf.Rad2Deg;
        return $"east +{dx:F2} m (shell clearance {clearance:F2}, target {EastGrowTarget:F1}), stairs pushed {push:F2} m to {slope:F1} deg, foot {FootClearance(root):F2} m from front wall, door-open gap {DoorOpenGap(root):F2} m, boxes {boxes}";
    }

    // 메시 꼭짓점을 뿌리 로컬에서 옮긴 사본
    private static Mesh MapMesh(Mesh src, Transform meshT, Transform root, System.Func<Vector3, Vector3> map, string name)
    {
        var edit = new MeshEdit(src);
        Matrix4x4 toRoot = root.worldToLocalMatrix * meshT.localToWorldMatrix, back = toRoot.inverse;
        for (int i = 0; i < edit.VertexCount; i++)
        {
            Vector3 p = toRoot.MultiplyPoint3x4(edit.Position(i)), q = map(p);
            if (q != p) edit.SetPosition(i, back.MultiplyPoint3x4(q));
        }
        return edit.ToMesh(name);
    }

    // 상자(뿌리 로컬에서 축과 나란한 것)의 여덟 모서리를 옮겨 다시 맞춘다. 바뀌면 true.
    private static bool RemapBox(BoxCollider box, Transform root, System.Func<Vector3, Vector3> map)
    {
        Matrix4x4 toRoot = root.worldToLocalMatrix * box.transform.localToWorldMatrix, back = toRoot.inverse;
        bool changed = false; Bounds nb = default;
        for (int i = 0; i < 8; i++)
        {
            Vector3 local = box.center + Vector3.Scale(box.size / 2f, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
            Vector3 r = toRoot.MultiplyPoint3x4(local), r2 = map(r);
            if (r2 != r) changed = true;
            Vector3 l2 = back.MultiplyPoint3x4(r2);
            if (i == 0) nb = new Bounds(l2, Vector3.zero); else nb.Encapsulate(l2);
        }
        if (!changed) return false;
        box.center = nb.center; box.size = nb.size;
        return true;
    }

    // 비탈 상자(로컬 z = 비탈 방향): 윗면 가운데 줄 두 끝을 옮기고 그 줄에 맞게 돌리고·늘이고·옮긴다
    private static void RemapSlopeBox(BoxCollider box, Transform root, System.Func<Vector3, Vector3> map)
    {
        Transform t = box.transform;
        Vector3 c = box.center, s = box.size;
        Vector3 a = t.TransformPoint(c + new Vector3(0f, s.y / 2f, s.z / 2f)), b = t.TransformPoint(c + new Vector3(0f, s.y / 2f, -s.z / 2f));
        Vector3 a2 = root.TransformPoint(map(root.InverseTransformPoint(a))), b2 = root.TransformPoint(map(root.InverseTransformPoint(b)));
        Vector3 oldDir = a - b, newDir = a2 - b2;
        if (oldDir.sqrMagnitude < 1e-8f || newDir.sqrMagnitude < 1e-8f) return;
        t.rotation = Quaternion.FromToRotation(oldDir, newDir) * t.rotation;
        s.z *= newDir.magnitude / oldDir.magnitude;
        box.size = s;
        Vector3 mid = t.TransformPoint(c + new Vector3(0f, s.y / 2f, 0f));
        t.position += (a2 + b2) / 2f - mid;
    }

    // 실내 동쪽 면(x = room.max.x)에서 +X로 쏜 광선이 겉 메시·겉 충돌 껍데기에 닿는 가장 짧은 거리(벽이 서는 높이·길이 전체, 앞뒤 벽 두께까지)
    public static float EastClearance(Transform root, string map, Bounds room)
    {
        var meshes = new List<(Mesh mesh, Matrix4x4 m)>();
        MeshFilter shell = Find(root, f => f.name == "B5_" + map);
        if (shell != null) meshes.Add((shell.sharedMesh, root.worldToLocalMatrix * shell.transform.localToWorldMatrix));
        foreach (MeshCollider mc in root.GetComponentsInChildren<MeshCollider>(true))
            if (mc.sharedMesh != null && mc.name.StartsWith("COL_")) meshes.Add((mc.sharedMesh, root.worldToLocalMatrix * mc.transform.localToWorldMatrix));
        float y0 = room.min.y - WallThickness, z0 = room.min.z - WallThickness;
        int ny = Mathf.CeilToInt((room.size.y + 2f * WallThickness) / ClearanceStep) + 1, nz = Mathf.CeilToInt((room.size.z + 2f * WallThickness) / ClearanceStep) + 1;
        var best = new float[ny, nz];
        for (int iy = 0; iy < ny; iy++) for (int iz = 0; iz < nz; iz++) best[iy, iz] = float.MaxValue;
        float x0 = room.max.x;
        foreach (var (mesh, m) in meshes)
        {
            Vector3[] v = mesh.vertices; int[] t = mesh.triangles;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = m.MultiplyPoint3x4(v[t[i]]), b = m.MultiplyPoint3x4(v[t[i + 1]]), c = m.MultiplyPoint3x4(v[t[i + 2]]);
                if (Mathf.Max(a.x, b.x, c.x) <= x0) continue;
                int ya = Mathf.Max(0, Mathf.CeilToInt((Mathf.Min(a.y, b.y, c.y) - y0) / ClearanceStep)), yb = Mathf.Min(ny - 1, Mathf.FloorToInt((Mathf.Max(a.y, b.y, c.y) - y0) / ClearanceStep));
                int za = Mathf.Max(0, Mathf.CeilToInt((Mathf.Min(a.z, b.z, c.z) - z0) / ClearanceStep)), zb = Mathf.Min(nz - 1, Mathf.FloorToInt((Mathf.Max(a.z, b.z, c.z) - z0) / ClearanceStep));
                for (int iy = ya; iy <= yb; iy++)
                    for (int iz = za; iz <= zb; iz++)
                    {
                        float d = RayX(new Vector3(x0, y0 + iy * ClearanceStep, z0 + iz * ClearanceStep), a, b, c);
                        if (d > 0f && d < best[iy, iz]) best[iy, iz] = d;
                    }
            }
        }
        float min = float.MaxValue;
        foreach (float d in best) min = Mathf.Min(min, d);
        return min;
    }

    // +X 광선과 삼각형(양면) — 거리, 안 맞으면 −1
    private static float RayX(Vector3 o, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 d = Vector3.right, e1 = b - a, e2 = c - a, p = Vector3.Cross(d, e2);
        float det = Vector3.Dot(e1, p);
        if (Mathf.Abs(det) < 1e-9f) return -1f;
        float inv = 1f / det;
        Vector3 s = o - a;
        float u = Vector3.Dot(s, p) * inv;
        if (u < 0f || u > 1f) return -1f;
        Vector3 q = Vector3.Cross(s, e1);
        float w = Vector3.Dot(d, q) * inv;
        if (w < 0f || u + w > 1f) return -1f;
        return Vector3.Dot(e2, q) * inv;
    }

    // ---------------------------------------------------------------- 시험·보고용 측정

    // 계단 발치(상자 윗면 낮은 끝)에서 문 쪽 실내 앞벽까지 수평 거리. 계단이 없으면 −1.
    public static float FootClearance(Transform root)
    {
        BoxCollider box = StairBox(root, "_Stairs");
        if (box == null || !TryFrame(root, out DoorFrame f)) return -1f;
        StairLine(box, root, out _, out Vector3 foot);
        return -f.Depth(foot);
    }

    // 문을 안쪽으로 활짝 연 문짝 끝(계단 쪽 문짝)과 계단 발치 사이 거리(문 두께 축). 계단이 없으면 −1.
    // 바깥으로만 여는 문짝(DoorLeafOutwardOnly)은 실내로 돌지 않으므로 빼고, 남은 문짝이 없으면 발치 앞 여유(FootClearance)와 같다.
    public static float DoorOpenGap(Transform root)
    {
        BoxCollider box = StairBox(root, "_Stairs");
        if (box == null || !TryFrame(root, out DoorFrame f)) return -1f;
        StairLine(box, root, out _, out Vector3 foot);
        float gap = -f.Depth(foot);
        foreach (InteractableDoor d in root.GetComponentsInChildren<InteractableDoor>(true))
            foreach (BoxCollider leaf in d.GetComponentsInChildren<BoxCollider>(true))
            {
                if (!leaf.name.StartsWith("Leaf_") || leaf.name == DoorLeafOutwardOnly.OutwardOnlyLeaf(d)) continue;
                Bounds b = BoundsInRoot(root, leaf.transform, new Bounds(leaf.center, leaf.size));
                Vector3 hinge = root.InverseTransformPoint(leaf.transform.position);
                if (Mathf.Abs(hinge[f.Across] - foot[f.Across]) > Mathf.Abs(b.size[f.Across]) + 3f) continue;   // 계단에서 먼 문짝
                float end = f.Depth(hinge) - b.size[f.Across];                                                // 안쪽으로 연 문짝 끝(문 폭만큼 실내로)
                gap = Mathf.Min(gap, end - f.Depth(foot));
            }
        return gap;
    }
}
