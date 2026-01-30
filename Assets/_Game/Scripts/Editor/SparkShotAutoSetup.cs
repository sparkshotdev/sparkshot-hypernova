// ═══════════════════════════════════════════════════════════════════════════
// DOSYA: Assets/_Game/Scripts/Editor/SparkShotAutoSetup.cs
// PROJE: SparkShot: Hypernova
// VERSİYON: 2.0 (Hatasız Final)
// ═══════════════════════════════════════════════════════════════════════════

#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using SparkShot.Core;
using SparkShot.Gameplay;
using SparkShot.Systems;
using SparkShot.Juice;

namespace SparkShot.Editor
{
    /// <summary>
    /// SparkShot Otomatik Kurulum Editörü
    /// Tek tıkla tüm sistemleri kurar ve düzeltir.
    /// </summary>
    public class SparkShotAutoSetup : EditorWindow
    {
        // ═══════════════════════════════════════════════════════════════════
        // MENU ITEMS
        // ═══════════════════════════════════════════════════════════════════

        [MenuItem("SparkShot/🚀 Auto Setup Window", false, 0)]
        public static void ShowWindow()
        {
            var window = GetWindow<SparkShotAutoSetup>("SparkShot Setup");
            window.minSize = new Vector2(350, 500);
        }

        [MenuItem("SparkShot/⚡ Quick Fix All", false, 1)]
        public static void QuickFix()
        {
            Log("═══════════════════════════════════════════════════════════");
            Log("🚀 SPARKSHOT AUTO-SETUP BAŞLIYOR...");
            Log("═══════════════════════════════════════════════════════════");

            int totalFixes = 0;

            totalFixes += Step1_FixCamera();
            totalFixes += Step2_SetupManagers();
            totalFixes += Step3_SetupSpark();
            totalFixes += Step4_SetupVoid();
            totalFixes += Step5_SetupJuice();
            totalFixes += Step6_CleanupOldScripts();

            Log("═══════════════════════════════════════════════════════════");
            Log($"✅ TAMAMLANDI! Toplam {totalFixes} düzeltme yapıldı.");
            Log("═══════════════════════════════════════════════════════════");

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        [MenuItem("SparkShot/📷 Fix Camera Only", false, 10)]
        public static void FixCameraOnly()
        {
            Step1_FixCamera();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        [MenuItem("SparkShot/🧹 Cleanup Old Scripts", false, 11)]
        public static void CleanupOnly()
        {
            Step6_CleanupOldScripts();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        // ═══════════════════════════════════════════════════════════════════
        // STEP 1: KAMERA
        // ═══════════════════════════════════════════════════════════════════

        private static int Step1_FixCamera()
        {
            Log("\n[1/6] 📷 KAMERA DÜZELTILIYOR...");
            int fixes = 0;

            // Ana kamerayı bul veya oluştur
            Camera mainCam = Camera.main;

            if (mainCam == null)
            {
                // Sahnedeki herhangi bir kamerayı bul
                Camera[] allCams = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
                if (allCams.Length > 0)
                {
                    mainCam = allCams[0];
                    mainCam.tag = "MainCamera";
                    Log($"   ✅ Mevcut kamera MainCamera olarak etiketlendi: {mainCam.name}");
                    fixes++;
                }
                else
                {
                    // Yeni kamera oluştur
                    GameObject camObj = new GameObject("Main Camera");
                    mainCam = camObj.AddComponent<Camera>();
                    camObj.AddComponent<AudioListener>();
                    camObj.tag = "MainCamera";
                    mainCam.orthographic = true;
                    mainCam.orthographicSize = 5f;
                    mainCam.transform.position = new Vector3(0, 0, -10);
                    Log("   ✅ Yeni Main Camera oluşturuldu");
                    fixes++;
                }
            }

            
            // MasterCameraController ekle
            var masterCam = mainCam.GetComponent<MasterCameraController>();
            if (masterCam == null)
            {
                masterCam = mainCam.gameObject.AddComponent<MasterCameraController>();
                Log("   ✅ MasterCameraController eklendi");
                fixes++;
            }
            else
            {
                Log("   ✓ MasterCameraController zaten mevcut");
            }

            // Spark'ı hedef olarak ata
            var spark = Object.FindFirstObjectByType<SparkController>();
            if (spark != null)
            {
                // SerializeField'a erişim
                var so = new SerializedObject(masterCam);
                var targetProp = so.FindProperty("_target");
                if (targetProp != null)
                {
                    targetProp.objectReferenceValue = spark.transform;
                    so.ApplyModifiedProperties();
                    Log($"   ✅ Kamera hedefi atandı: {spark.name}");
                    fixes++;
                }
            }

            // Diğer kameraları devre dışı bırak
            Camera[] cameras = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
            foreach (var cam in cameras)
            {
                if (cam != mainCam && cam.enabled)
                {
                    cam.enabled = false;
                    Log($"   ⚠️ Ekstra kamera devre dışı: {cam.name}");
                    fixes++;
                }
            }

            return fixes;
        }

        // ═══════════════════════════════════════════════════════════════════
        // STEP 2: MANAGERS
        // ═══════════════════════════════════════════════════════════════════

        private static int Step2_SetupManagers()
        {
            Log("\n[2/6] 👑 MANAGER'LAR KONTROL EDİLİYOR...");
            int fixes = 0;

            // GameManager
            var gm = Object.FindFirstObjectByType<GameManager>();
            if (gm == null)
            {
                GameObject obj = new GameObject("[GameManager]");
                obj.AddComponent<GameManager>();
                Log("   ✅ GameManager oluşturuldu");
                fixes++;
            }
            else
            {
                Log("   ✓ GameManager mevcut");
            }

            // InputManager
            var im = Object.FindFirstObjectByType<Input.InputManager>();
            if (im == null)
            {
                GameObject obj = new GameObject("[InputManager]");
                obj.AddComponent<Input.InputManager>();
                Log("   ✅ InputManager oluşturuldu");
                fixes++;
            }
            else
            {
                Log("   ✓ InputManager mevcut");
            }

            return fixes;
        }

        // ═══════════════════════════════════════════════════════════════════
        // STEP 3: SPARK
        // ═══════════════════════════════════════════════════════════════════

        private static int Step3_SetupSpark()
        {
            Log("\n[3/6] 🚀 SPARK KONTROL EDİLİYOR...");
            int fixes = 0;

            var spark = Object.FindFirstObjectByType<SparkController>();
            if (spark == null)
            {
                Log("   ⚠️ SparkController bulunamadı! Sahnede Spark objesi olmalı.");
                return fixes;
            }

            // Tag
            if (!spark.CompareTag("Player"))
            {
                spark.gameObject.tag = "Player";
                Log("   ✅ Spark tag = 'Player'");
                fixes++;
            }

            // Rigidbody2D
            var rb = spark.GetComponent<Rigidbody2D>();
            if (rb == null)
            {
                rb = spark.gameObject.AddComponent<Rigidbody2D>();
                rb.gravityScale = 0;
                rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                Log("   ✅ Rigidbody2D eklendi");
                fixes++;
            }

            // Collider
            var col = spark.GetComponent<CircleCollider2D>();
            if (col == null)
            {
                col = spark.gameObject.AddComponent<CircleCollider2D>();
                col.radius = 0.3f;
                Log("   ✅ CircleCollider2D eklendi");
                fixes++;
            }

            Log($"   ✓ Spark hazır: {spark.name}");
            return fixes;
        }

        // ═══════════════════════════════════════════════════════════════════
        // STEP 4: VOID
        // ═══════════════════════════════════════════════════════════════════

        private static int Step4_SetupVoid()
        {
            Log("\n[4/6] 🌑 VOID KONTROL EDİLİYOR...");
            int fixes = 0;

            var theVoid = Object.FindFirstObjectByType<TheVoid>();
            if (theVoid == null)
            {
                Log("   ⚠️ TheVoid bulunamadı! Sahnede Void objesi olmalı.");
                return fixes;
            }

            Log($"   ✓ TheVoid hazır: {theVoid.name}");
            return fixes;
        }

        // ═══════════════════════════════════════════════════════════════════
        // STEP 5: JUICE
        // ═══════════════════════════════════════════════════════════════════

        private static int Step5_SetupJuice()
        {
            Log("\n[5/6] 🎨 JUICE SİSTEMLERİ KONTROL EDİLİYOR...");
            int fixes = 0;

            // JuiceManager
            var jm = Object.FindFirstObjectByType<JuiceManager>();
            if (jm == null)
            {
                GameObject obj = new GameObject("[JuiceManager]");
                obj.AddComponent<JuiceManager>();
                Log("   ✅ JuiceManager oluşturuldu");
                fixes++;
            }
            else
            {
                Log("   ✓ JuiceManager mevcut");
            }

            // HitStopController
            var hs = Object.FindFirstObjectByType<HitStopController>();
            if (hs == null)
            {
                GameObject obj = new GameObject("[HitStopController]");
                obj.AddComponent<HitStopController>();
                Log("   ✅ HitStopController oluşturuldu");
                fixes++;
            }
            else
            {
                Log("   ✓ HitStopController mevcut");
            }

            return fixes;
        }

        // ═══════════════════════════════════════════════════════════════════
        // STEP 6: CLEANUP
        // ═══════════════════════════════════════════════════════════════════

        private static int Step6_CleanupOldScripts()
        {
            Log("\n[6/6] 🧹 ESKİ SCRİPTLER TEMİZLENİYOR...");
            int fixes = 0;

            // ScreenShakeController (artık MasterCameraController yönetiyor)
            var oldShake = Object.FindFirstObjectByType<MasterCameraController>();
            if (oldShake != null)
            {
                Object.DestroyImmediate(oldShake.gameObject);
                Log("   ✅ Eski MasterCameraController silindi");
                fixes++;
            }

            // JuiceEventBridge dosyasını kontrol et
            string bridgePath = "Assets/_Game/Scripts/Bridges/JuiceEventBridge.cs";
            if (System.IO.File.Exists(bridgePath))
            {
                Log("   ⚠️ JuiceEventBridge.cs dosyasını manuel olarak silin!");
                Log($"      Yol: {bridgePath}");
            }

            return fixes;
        }

        // ═══════════════════════════════════════════════════════════════════
        // HELPER METHODS
        // ═══════════════════════════════════════════════════════════════════

        private static int RemoveComponent<T>(GameObject obj, string typeName) where T : Component
        {
            var components = obj.GetComponents<T>();
            int removed = 0;

            foreach (var comp in components)
            {
                if (comp.GetType().Name == typeName)
                {
                    Object.DestroyImmediate(comp);
                    Log($"   ⚠️ {typeName} kaldırıldı");
                    removed++;
                }
            }

            return removed;
        }

        private static void Log(string message)
        {
            Debug.Log(message);
        }

        // ═══════════════════════════════════════════════════════════════════
        // WINDOW GUI
        // ═══════════════════════════════════════════════════════════════════

        private Vector2 scrollPos;

        private void OnGUI()
        {
            scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

            // Başlık
            GUILayout.Space(10);
            EditorGUILayout.LabelField("🚀 SPARKSHOT AUTO-SETUP", EditorStyles.boldLabel);
            GUILayout.Space(10);

            // Ana buton
            EditorGUILayout.BeginVertical("box");

            GUI.backgroundColor = new Color(0.2f, 0.8f, 0.2f);
            if (GUILayout.Button("⚡ QUICK FIX ALL", GUILayout.Height(50)))
            {
                QuickFix();
            }
            GUI.backgroundColor = Color.white;

            EditorGUILayout.EndVertical();

            GUILayout.Space(10);

            // Tek tek butonlar
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("Ayrı İşlemler:", EditorStyles.boldLabel);

            if (GUILayout.Button("📷 Kamera Düzelt", GUILayout.Height(30)))
            {
                Step1_FixCamera();
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            }

            if (GUILayout.Button("👑 Manager'ları Kur", GUILayout.Height(30)))
            {
                Step2_SetupManagers();
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            }

            if (GUILayout.Button("🎨 Juice Sistemlerini Kur", GUILayout.Height(30)))
            {
                Step5_SetupJuice();
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            }

            if (GUILayout.Button("🧹 Eski Scriptleri Temizle", GUILayout.Height(30)))
            {
                Step6_CleanupOldScripts();
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            }

            EditorGUILayout.EndVertical();

            GUILayout.Space(20);

            // Durum göstergesi
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("Sistem Durumu:", EditorStyles.boldLabel);

            DrawStatus("GameManager", Object.FindFirstObjectByType<GameManager>() != null);
            DrawStatus("InputManager", Object.FindFirstObjectByType<Input.InputManager>() != null);
            DrawStatus("SparkController", Object.FindFirstObjectByType<SparkController>() != null);
            DrawStatus("TheVoid", Object.FindFirstObjectByType<TheVoid>() != null);
            DrawStatus("MasterCameraController", Object.FindFirstObjectByType<MasterCameraController>() != null);
            DrawStatus("JuiceManager", Object.FindFirstObjectByType<JuiceManager>() != null);
            DrawStatus("HitStopController", Object.FindFirstObjectByType<HitStopController>() != null);

            EditorGUILayout.EndVertical();

            GUILayout.Space(10);

            // Uyarı
            EditorGUILayout.HelpBox(
                "⚠️ MANUEL SİLMENİZ GEREKEN DOSYALAR:\n" +
                "• Assets/_Game/Scripts/Bridges/JuiceEventBridge.cs\n" +
                "• Assets/_Game/Scripts/Juice/ScreenShakeController.cs",
                MessageType.Warning);

            EditorGUILayout.EndScrollView();
        }

        private void DrawStatus(string name, bool ok)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(ok ? "✅" : "❌", GUILayout.Width(25));
            EditorGUILayout.LabelField(name);
            EditorGUILayout.EndHorizontal();
        }
    }
}
#endif