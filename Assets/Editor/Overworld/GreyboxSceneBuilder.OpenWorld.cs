using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HunterSystem.Editor
{
    /// <summary>
    /// The open world to play together (the test build, 2026-11-18): the continent scene (ticket 45) with the co-op
    /// scene's parts added: the host-or-join menu, local and Steam networks, players made as they join, boss
    /// telegraphs, raid marks and the shop. Players start in the guild town, take work from the gate board or walk to a
    /// gate's entrance and press E there, and come back out where they went in.
    /// Made from Continent.unity as it is (no new bake), so rebuild the continent first when its recipe changes.
    /// Unity -batchmode -quit -projectPath . -executeMethod HunterSystem.Editor.GreyboxSceneBuilder.BuildOpenWorld
    /// </summary>
    public static partial class GreyboxSceneBuilder
    {
        public const string OpenWorldScenePath = "Assets/Scenes/OpenWorld.unity";

        [MenuItem("Hunter System/Overworld/Rebuild Open World Scene")]
        public static void BuildOpenWorld()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ContinentScenePath) == null) BuildContinent();
            var scene = EditorSceneManager.OpenScene(ContinentScenePath, OpenSceneMode.Single);

            // Players are made by the online views as they join; the continent's own "Player 1" would stand idle in town.
            var player = GameObject.Find("Player 1");
            if (player != null) Object.DestroyImmediate(player);
            var simulation = GameObject.Find("Simulation");
            AddCoopParts(simulation);

            EditorSceneManager.SaveScene(scene, OpenWorldScenePath); // a new scene; Continent.unity stays as it was
            RegisterScenes();
            Debug.Log($"Open world scene: {OpenWorldScenePath}");
        }
    }
}
