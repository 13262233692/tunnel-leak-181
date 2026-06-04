using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace TunnelInspection.Editor
{
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        static ProjectSetup()
        {
            EnsureSceneExists();
        }

        [MenuItem("Tunnel Inspection/Create Main Scene")]
        public static void CreateMainScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject setupHelper = new GameObject("SceneSetup");
            setupHelper.AddComponent<SceneSetup>();

            Light light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 0.5f;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            EditorSceneManager.SaveScene(scene, "Assets/Scenes/MainScene.unity");
            Debug.Log("[ProjectSetup] 主场景已创建");
        }

        private static void EnsureSceneExists()
        {
            if (!System.IO.File.Exists("Assets/Scenes/MainScene.unity"))
            {
                System.IO.Directory.CreateDirectory("Assets/Scenes");
            }
        }
    }
}
