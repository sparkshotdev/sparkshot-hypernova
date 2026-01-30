#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

namespace SparkShot.Editor
{
    public static class CleanMissingScripts
    {
        [MenuItem("SparkShot/🧹 Clean Missing Scripts")]
        public static void CleanAll()
        {
            int count = 0;
            
            // Sahnedeki tüm objeleri tara
            GameObject[] allObjects = GameObject.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
            
            foreach (GameObject go in allObjects)
            {
                int removed = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
                if (removed > 0)
                {
                    count += removed;
                    Debug.Log($"[CleanUp] {go.name}: {removed} missing script kaldırıldı");
                }
            }
            
            if (count > 0)
            {
                Debug.Log($"[CleanUp] ✅ Toplam {count} missing script temizlendi!");
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                    UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            }
            else
            {
                Debug.Log("[CleanUp] ✅ Missing script bulunamadı!");
            }
        }
    }
}
#endif