using System;
using UnityEditor;

// 판에 쓰는 맵 씬 경로(에디터 도구·시험 공용). 옛 1세대 Game_<Map> 씬과 그 빌더(MapSceneBuilder·MapCompactor)는
// Request1009Plan.md §47 CL5에서 없앴다. 지금 판의 맵은 실제 모델 맵(SceneNames.RealMapScenes)과 나머지 Test_<Map>이다.
public static class MapScenes
{
    public static readonly string[] MapNames = { "CandyForest", "GingerbreadVillage", "ChocolateFactory", "CursedCandyCarnival", "HeavenOfBakery" };

    // 통행 격자의 기본 반경(m) — 옛 축소 맵 기준(한 변 140 m). 실제 모델 맵 빌더는 맵마다 Options.Half를 따로 준다.
    public const float DefaultGridHalf = 70f;

    public static bool IsRealMap(string map) => Array.IndexOf(SceneNames.RealMapScenes, map) >= 0;

    // 그 맵이 판에서 쓰는 씬: 실제 모델 맵이면 Assets/Scenes/Maps/<Map>.unity, 아니면 Test_<Map>.
    public static string ScenePath(string map) => IsRealMap(map) ? $"Assets/Scenes/Maps/{map}.unity" : TestMapBuilder.ScenePath(map);
    // 실제 모델 맵 빌더의 원본 틀(Test_<Map>)이 있는 곳 — §74 P19 정리 때 Scenes/Maps/Test에서 옮겼다.
    public const string SourceFolder = "Assets/_CleanupBackup/2026-11-13";

    // 빌더가 실제 씬을 원본 틀로 새로 만든다: 원본이 없으면 아무것도 지우지 않고 false(Request1202Plan.md 11.6 — 예전에는 실제 씬을
    // 먼저 지운 뒤 없는 원본을 복사하려다 실제 씬만 사라질 수 있었다). 원본이 있으면 예전처럼 대상을 지우고 복사한다.
    public static bool ReplaceSceneFromSource(string source, string target, out string error)
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(source) == null) { error = "source scene missing: " + source; return false; }
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(target) != null) AssetDatabase.DeleteAsset(target);
        if (!AssetDatabase.CopyAsset(source, target)) { error = "copy failed"; return false; }
        error = null;
        return true;
    }
}
