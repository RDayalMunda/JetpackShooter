using UnityEditor;
using UnityEditor.SceneManagement;

namespace JetpackShooter.Editor
{
    /// <summary>Makes the Play button open the main menu, whichever scene is being edited.</summary>
    [InitializeOnLoad]
    static class PlayFromMenu
    {
        const string MenuScene = "Assets/_Game/Scenes/Menu.unity";

        static PlayFromMenu() => EditorApplication.delayCall += Apply;

        static void Apply()
        {
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuScene);
        }
    }
}
