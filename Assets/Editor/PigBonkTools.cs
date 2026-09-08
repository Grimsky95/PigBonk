using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class PigBonkTools
{
    private const string ScenePath = "Assets/Scenes/PigBonk.unity";
    static PigBonkTools() { EditorApplication.delayCall += EnsureScene; }

    private static void EnsureScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || System.IO.File.Exists(ScenePath)) return;
        var previous = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        var root = new GameObject("PigBonk Prototype");
        SceneManager.MoveGameObjectToScene(root, scene);
        root.AddComponent<PigBonkPrototype>();
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorSceneManager.CloseScene(scene, true);
        if (previous.IsValid()) SceneManager.SetActiveScene(previous);
        Debug.Log("PigBonk: scene ready. Use PigBonk > Ouvrir le prototype, then Play.");
    }

    [MenuItem("PigBonk/Ouvrir le prototype")]
    public static void Open()
    {
        if (EditorApplication.isPlaying) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EnsureScene();
        EditorSceneManager.OpenScene(ScenePath);
    }
}
