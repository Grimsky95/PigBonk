using UnityEditor;
using UnityEditor.SceneManagement;
namespace PigBonk.Workshop {
 public static class WorkshopMenu {
  [MenuItem("PigBonk/Ouvrir la table sombre (nouvelle version)")]
  public static void Open() {
   if (EditorApplication.isPlaying) return;
   if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
   EditorSceneManager.OpenScene("Assets/PigBonkWorkshop/Scenes/PigBonkWorkshop.unity");
  }
 }
}
