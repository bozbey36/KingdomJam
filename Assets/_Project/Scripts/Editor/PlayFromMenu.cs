using UnityEditor;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
static class PlayFromMenu
{
    const string Key = "Versatil.PlayFromMenu";
    const string Item = "Versatil/Play From Main Menu";
    const string MenuScene = "Assets/_Project/Scenes/MainMenu.unity";

    static PlayFromMenu()
    {
        EditorApplication.delayCall += Apply;
        EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.ExitingEditMode) Apply(); };
    }

    [MenuItem(Item)]
    static void Toggle()
    {
        EditorPrefs.SetBool(Key, !EditorPrefs.GetBool(Key, true));
        Apply();
    }

    [MenuItem(Item, true)]
    static bool ToggleCheck()
    {
        Menu.SetChecked(Item, EditorPrefs.GetBool(Key, true));
        return true;
    }

    static void Apply()
    {
        EditorSceneManager.playModeStartScene = EditorPrefs.GetBool(Key, true) ? AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuScene) : null;
    }
}
