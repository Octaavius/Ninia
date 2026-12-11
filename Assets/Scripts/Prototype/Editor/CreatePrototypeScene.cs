using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NiniaPrototype.EditorTools
{
    public static class CreatePrototypeScene
    {
        const string ScenePath = "Assets/Scenes/CombatPrototype.unity";

        [MenuItem("Ninia/Create Combat Prototype Scene")]
        static void Create()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null &&
                !EditorUtility.DisplayDialog("Combat prototype", $"{ScenePath} already exists. Replace it?", "Replace", "Cancel"))
                return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.12f, 0.16f);
            camGo.transform.position = new Vector3(0f, 0f, -10f);

            var game = new GameObject("CombatPrototype").AddComponent<ProtoGame>();
            game.ninjaSprite = LoadSprite("Assets/Images/Creatures/Ninja v3.png");
            game.slimeSprite = LoadSprite("Assets/Images/Creatures/Slime.png");
            game.skeletonSprite = LoadSprite("Assets/Images/Creatures/skeleton.png");
            game.sharkSprite = LoadSprite("Assets/Images/Creatures/Shark.png");
            game.bossSprite = LoadSprite("Assets/Images/Creatures/Boss png colorful.png");

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"Combat prototype scene saved to {ScenePath}. Press Play and click (or right-click) to strike.");
        }

        static Sprite LoadSprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) Debug.LogWarning($"Sprite not found at {path}; a circle will be drawn instead.");
            return sprite;
        }
    }
}
