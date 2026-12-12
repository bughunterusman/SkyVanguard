using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SkyVanguard.Editor
{
    [InitializeOnLoad]
    public static class FlightProjectStartup
    {
        const string MenuScene = "Assets/_Game/Scenes/MainMenu.unity";
        const string OpenRequest = "Temp/SkyVanguard.open";
        static double nextCheck;

        static FlightProjectStartup()
        {
            if(Application.isBatchMode)return;
            EditorApplication.delayCall += Initialize;
            EditorApplication.update += CheckLauncher;
        }

        static void Initialize()
        {
            var menu = AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuScene);
            if(!menu || EditorApplication.isPlayingOrWillChangePlaymode)return;
            EditorSceneManager.playModeStartScene = menu;
            var scene=SceneManager.GetActiveScene();
            if(string.IsNullOrEmpty(scene.path) && !scene.isDirty)
                EditorSceneManager.OpenScene(MenuScene);
        }

        static void CheckLauncher()
        {
            if(EditorApplication.timeSinceStartup < nextCheck)return;
            nextCheck=EditorApplication.timeSinceStartup+0.5;
            if(EditorApplication.isCompiling || EditorApplication.isUpdating || !File.Exists(OpenRequest))return;
            File.Delete(OpenRequest);
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(SceneManager.GetActiveScene().path==MenuScene)return;
            if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(MenuScene);
        }
    }
}
