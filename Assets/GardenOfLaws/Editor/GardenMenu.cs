// Adds the menu "Garden of Laws > Create Level 1 Scene".
// It makes a new scene with a camera and the Level1Game object, saves it,
// and adds it to the build list. Then just press Play.
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GardenOfLaws.EditorTools
{
    public static class GardenMenu
    {
        const string SceneDir = "Assets/GardenOfLaws/Scenes";
        const string ScenePath = SceneDir + "/Level1_Flower.unity";

        [MenuItem("Garden of Laws/Create Level 1 Scene")]
        public static void CreateLevel1()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("Garden of Laws", "Level1_Flower.unity already exists. Replace it?", "Replace", "Cancel"))
                return;

            Directory.CreateDirectory(SceneDir);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.NightSoil;
            camGo.transform.position = new Vector3(0, 0, -10);

            new GameObject("Level1_Flower").AddComponent<Level1Game>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuild(ScenePath);
            AssetDatabase.Refresh();
            Debug.Log("[Garden of Laws] Created " + ScenePath + ". Press Play!");
        }

        [MenuItem("Garden of Laws/Open Level 1 Scene")]
        public static void OpenLevel1()
        {
            if (!File.Exists(ScenePath)) { CreateLevel1(); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        static void AddToBuild(string path)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var s in list) if (s.path == path) return;
            list.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
#endif
