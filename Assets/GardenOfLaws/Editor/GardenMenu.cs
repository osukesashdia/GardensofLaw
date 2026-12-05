// Adds the menu "Garden of Laws > Create / Open Level 1, 2, 3 Scene" and "Reset Book of Laws".
// Each Create item makes a scene with a camera and the level object, saves it,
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
        const string Scene1 = SceneDir + "/Level1_Flower.unity";
        const string Scene2 = SceneDir + "/Level2_Snowflake.unity";
        const string Scene3 = SceneDir + "/Level3_FlowerTool.unity";

        const string SceneGarden = SceneDir + "/Garden.unity";

        [MenuItem("Garden of Laws/Create Garden Scene (all levels)")]
        public static void CreateGarden() => CreateScene(SceneGarden, "Garden", typeof(GardenHub));

        [MenuItem("Garden of Laws/Open Garden Scene (all levels)")]
        public static void OpenGarden() => OpenScene(SceneGarden, CreateGarden);

        [MenuItem("Garden of Laws/Create Level 1 Scene")]
        public static void CreateLevel1() => CreateScene(Scene1, "Level1_Flower", typeof(Level1Game));

        [MenuItem("Garden of Laws/Create Level 2 Scene")]
        public static void CreateLevel2() => CreateScene(Scene2, "Level2_Snowflake", typeof(Level2Game));

        [MenuItem("Garden of Laws/Create Level 3 Scene")]
        public static void CreateLevel3() => CreateScene(Scene3, "Level3_FlowerTool", typeof(Level3Game));

        [MenuItem("Garden of Laws/Open Level 1 Scene")]
        public static void OpenLevel1() => OpenScene(Scene1, CreateLevel1);

        [MenuItem("Garden of Laws/Open Level 2 Scene")]
        public static void OpenLevel2() => OpenScene(Scene2, CreateLevel2);

        [MenuItem("Garden of Laws/Open Level 3 Scene")]
        public static void OpenLevel3() => OpenScene(Scene3, CreateLevel3);

        [MenuItem("Garden of Laws/Reset Book of Laws")]
        public static void ResetBook()
        {
            LawPages.ResetAll();
            Debug.Log("[Garden of Laws] Book of Laws reset: all pages are empty again.");
        }

        static void CreateScene(string path, string objectName, System.Type component)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (File.Exists(path) &&
                !EditorUtility.DisplayDialog("Garden of Laws", Path.GetFileName(path) + " already exists. Replace it?", "Replace", "Cancel"))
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

            new GameObject(objectName).AddComponent(component);

            EditorSceneManager.SaveScene(scene, path);
            AddToBuild(path);
            AssetDatabase.Refresh();
            Debug.Log("[Garden of Laws] Created " + path + ". Press Play!");
        }

        static void OpenScene(string path, System.Action create)
        {
            if (!File.Exists(path)) { create(); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(path);
        }

        static void AddToBuild(string path)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var s in list) if (s.path == path) return;
            list.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
#endif
