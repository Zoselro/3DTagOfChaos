using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 나무 스킨 설치 도구(Request1127 13부). 첫 로비 그림 세트로 설정 창·메뉴 창·확인 창·대기실 화면을 칠한다.
// 여러 번 실행해도 같은 결과. 첫 로비 자체(LobbySkinInstaller)는 건드리지 않는다. Play 중에는 하지 않는다.
public static class WoodSkinInstaller
{
    public const string SkinPath = "Assets/Resources/UI/WoodSkin.asset";
    private const string Art = "Assets/08. Resources/LobbyUI/";
    public const string SettingsPrefab = "Assets/04. Prefabs/UI/SettingsMenu.prefab";
    public const string ConfirmPrefab = "Assets/Resources/UI/Popup/ConfirmDialog/ConfirmDialog.prefab";
    public const string GameLobbyPanelPrefab = "Assets/Resources/UI/Scene/GameLobbyPanel/GameLobbyPanel.prefab";
    public const string PlayerItemPrefab = "Assets/Resources/UI/Scene/PlayerListItem/PlayerListItem.prefab";
    public const string CorePrefab = "Assets/04. Prefabs/Scene/GameSceneCore.prefab";
    public const string LobbyScene = "Assets/Scenes/LobbyScene.unity";
    public const string WaitingScene = "Assets/Scenes/GameLobbyScene.unity";

    [MenuItem("Tools/TagOfChaos/UI/Apply Wood Skin")]
    private static void Menu() => Debug.Log(ApplyAll());

    public static WoodSkinSO EnsureSkin()
    {
        var skin = AssetDatabase.LoadAssetAtPath<WoodSkinSO>(SkinPath);
        if (skin == null)
        {
            skin = ScriptableObject.CreateInstance<WoodSkinSO>();
            AssetDatabase.CreateAsset(skin, SkinPath);
        }
        skin.panel = S("Frame_Main"); skin.subPanel = S("Frame_List"); skin.button = S("Btn_Wood"); skin.primaryButton = S("Btn_Primary");
        skin.field = S("Field"); skin.arrowLeft = S("Btn_ArrowL"); skin.arrowRight = S("Btn_ArrowR");
        skin.scrollTrack = S("ScrollTrack"); skin.scrollHandle = S("ScrollHandle"); skin.row = S("Row_Room"); skin.bar = S("Bar");
        string g = AssetDatabase.FindAssets("NotoSansKR SDF t:TMP_FontAsset").FirstOrDefault();
        skin.font = g != null ? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(g)) : null;
        EditorUtility.SetDirty(skin);
        AssetDatabase.SaveAssets();
        return skin;
    }

    private static Sprite S(string n) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + n + ".png");

    public static string ApplyAll()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "[WoodSkin] Not while playing.";
        var log = new StringBuilder();
        WoodSkinSO skin = EnsureSkin();
        if (!skin.Complete) return "[WoodSkin] Skin asset is missing sprites or the font.";

        Prefab(SettingsPrefab, root => new SettingsMenuSkin().Apply(root, skin), log);
        Prefab(ConfirmPrefab, root => new ConfirmDialogSkin().Apply(root, skin), log);
        Prefab(GameLobbyPanelPrefab, root => new GameLobbyPanelSkin().Apply(root, skin), log);
        Prefab(PlayerItemPrefab, root => new PlayerListItemSkin().Apply(root, skin), log);
        // Prefab(CorePrefab, root => Shared(root, skin), log);
        Prefab(CorePrefab, root => Shared(root, skin) + new HudChatSkin().Apply(root, skin), log); // 14부 D2 채팅 칸

        string active = EditorSceneManager.GetActiveScene().path;
        Scene(LobbyScene, root => Each(root, "LobbyEscMenu", t => new LobbyEscMenuSkin().Apply(t, skin)) + Shared(root, skin), log);
        Scene(WaitingScene, root => Shared(root, skin)
                                    + Each(root, "SkinSelectPanel", t => new SkinSelectSkin().Apply(t, skin))
                                    + Each(root, "GameLobbyPanel", t => new GameLobbyPanelSkin().Apply(t, skin)), log);
        if (!string.IsNullOrEmpty(active)) EditorSceneManager.OpenScene(active);
        AssetDatabase.SaveAssets();
        return log.ToString();
    }

    // 여러 화면에 함께 들어 있는 것: ESC 메뉴·설정 창 사본·확인 창 사본
    private static int Shared(Transform root, WoodSkinSO skin) =>
        Each(root, "EscMenu", t => new EscMenuSkin().Apply(t, skin))
        + Each(root, "SettingsMenu", t => new SettingsMenuSkin().Apply(t, skin))
        + EachConfirm(root, skin);

    private static int EachConfirm(Transform root, WoodSkinSO skin)
    {
        int n = 0;
        foreach (ConfirmDialog d in root.GetComponentsInChildren<ConfirmDialog>(true))
        {
            ConfirmDialogSkin.StretchFull((RectTransform)d.transform); // 사본이 예전 자리(500×250)를 덮어쓰고 있으면 화면 전체로
            n += new ConfirmDialogSkin().Apply(d.transform, skin);
        }
        return n;
    }

    private static int Each(Transform root, string name, System.Func<Transform, int> f)
    {
        int n = 0;
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true).Where(x => x.name == name).ToArray()) n += f(t);
        return n;
    }

    private static void Prefab(string path, System.Func<Transform, int> f, StringBuilder log)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            int n = f(root.transform);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            log.Append($"{System.IO.Path.GetFileName(path)}: {n}\n");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    private static void Scene(string path, System.Func<Transform, int> f, StringBuilder log)
    {
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        int n = 0;
        foreach (GameObject go in scene.GetRootGameObjects()) n += f(go.transform);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.Append($"{System.IO.Path.GetFileName(path)}: {n}\n");
    }
}
