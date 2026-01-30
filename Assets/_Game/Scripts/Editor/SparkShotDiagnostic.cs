// ═══════════════════════════════════════════════════════════════════════════
// SPARKSHOT DIAGNOSTIC - AAA EDITOR TOOL
// Tarih: 30 Ocak 2026
// Versiyon: 1.0
// Amaç: Tüm sistemleri denetle, eksikleri raporla, tek tıkla düzelt
// ═══════════════════════════════════════════════════════════════════════════

#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;

namespace SparkShot.Editor
{
    public class SparkShotDiagnostic : EditorWindow
    {
        // ═══════════════════════════════════════════════════════════════════
        // PENCERE AÇMA
        // ═══════════════════════════════════════════════════════════════════
        
        [MenuItem("SparkShot/🔍 Diagnostic Panel", false, 0)]
        public static void ShowWindow()
        {
            var window = GetWindow<SparkShotDiagnostic>("SparkShot Diagnostic");
            window.minSize = new Vector2(500, 600);
            window.Show();
        }

        [MenuItem("SparkShot/⚡ Quick Fix All", false, 1)]
        public static void QuickFixAll()
        {
            var diagnostic = new SparkShotDiagnostic();
            diagnostic.RunAllFixes();
        }

        [MenuItem("SparkShot/📊 Generate Report", false, 2)]
        public static void GenerateReport()
        {
            var window = GetWindow<SparkShotDiagnostic>("SparkShot Diagnostic");
            window.RunDiagnostics();
            window.GenerateFullReport();
        }

        // ═══════════════════════════════════════════════════════════════════
        // VERİ YAPILARI
        // ═══════════════════════════════════════════════════════════════════

        private enum DiagnosticStatus
        {
            OK,
            Warning,
            Error,
            Missing,
            NotChecked
        }

        private class DiagnosticResult
        {
            public string category;
            public string name;
            public DiagnosticStatus status;
            public string message;
            public string fixAction;
            public Action fixMethod;

            public DiagnosticResult(string cat, string n, DiagnosticStatus s, string msg, string fix = null, Action fixM = null)
            {
                category = cat;
                name = n;
                status = s;
                message = msg;
                fixAction = fix;
                fixMethod = fixM;
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // DEĞİŞKENLER
        // ═══════════════════════════════════════════════════════════════════

        private List<DiagnosticResult> _results = new List<DiagnosticResult>();
        private Vector2 _scrollPosition;
        private bool _diagnosticsRan = false;
        private DateTime _lastRunTime;

        // Kategori fold durumları
        private Dictionary<string, bool> _categoryFolds = new Dictionary<string, bool>()
        {
            { "Scene Hierarchy", true },
            { "Core Systems", true },
            { "Gameplay Systems", true },
            { "UI Systems", true },
            { "Camera", true },
            { "Prefabs & References", true },
            { "Tags & Layers", true },
            { "Project Structure", true }
        };

        // Stil cache
        private GUIStyle _headerStyle;
        private GUIStyle _statusOK;
        private GUIStyle _statusWarning;
        private GUIStyle _statusError;
        private GUIStyle _categoryStyle;
        private bool _stylesInitialized = false;

        // ═══════════════════════════════════════════════════════════════════
        // GUI
        // ═══════════════════════════════════════════════════════════════════

        private void OnGUI()
        {
            InitStyles();
            DrawHeader();
            DrawToolbar();
            DrawResults();
            DrawFooter();
        }

        private void InitStyles()
        {
            if (_stylesInitialized) return;

            _headerStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 18,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.9f, 0.7f, 0.2f) }
            };

            _statusOK = new GUIStyle(EditorStyles.label)
            {
                normal = { textColor = new Color(0.3f, 0.9f, 0.3f) }
            };

            _statusWarning = new GUIStyle(EditorStyles.label)
            {
                normal = { textColor = new Color(1f, 0.8f, 0.2f) }
            };

            _statusError = new GUIStyle(EditorStyles.label)
            {
                normal = { textColor = new Color(1f, 0.3f, 0.3f) }
            };

            _categoryStyle = new GUIStyle(EditorStyles.foldout)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold
            };

            _stylesInitialized = true;
        }

        private void DrawHeader()
        {
            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("🚀 SPARKSHOT DIAGNOSTIC", _headerStyle);
            EditorGUILayout.LabelField("Proje Sağlık Kontrolü", EditorStyles.centeredGreyMiniLabel);
            EditorGUILayout.Space(5);

            // Özet bar
            if (_diagnosticsRan)
            {
                int ok = _results.Count(r => r.status == DiagnosticStatus.OK);
                int warn = _results.Count(r => r.status == DiagnosticStatus.Warning);
                int err = _results.Count(r => r.status == DiagnosticStatus.Error || r.status == DiagnosticStatus.Missing);

                EditorGUILayout.BeginHorizontal("box");
                GUILayout.FlexibleSpace();
                EditorGUILayout.LabelField($"✅ {ok}", _statusOK, GUILayout.Width(50));
                EditorGUILayout.LabelField($"⚠️ {warn}", _statusWarning, GUILayout.Width(50));
                EditorGUILayout.LabelField($"❌ {err}", _statusError, GUILayout.Width(50));
                GUILayout.FlexibleSpace();
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.LabelField($"Son Kontrol: {_lastRunTime:HH:mm:ss}", EditorStyles.centeredGreyMiniLabel);
            }

            EditorGUILayout.Space(5);
        }

        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("🔍 Tüm Sistemleri Tara", GUILayout.Height(35)))
            {
                RunDiagnostics();
            }

            if (GUILayout.Button("⚡ Tümünü Düzelt", GUILayout.Height(35)))
            {
                if (EditorUtility.DisplayDialog("SparkShot Diagnostic",
                    "Tüm düzeltilebilir sorunlar otomatik olarak çözülecek.\nDevam edilsin mi?",
                    "Evet, Düzelt", "İptal"))
                {
                    RunAllFixes();
                }
            }

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.Space(10);
        }

        private void DrawResults()
        {
            if (!_diagnosticsRan)
            {
                EditorGUILayout.HelpBox("Tarama başlatmak için 'Tüm Sistemleri Tara' butonuna tıklayın.", MessageType.Info);
                return;
            }

            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);

            // Kategorilere göre grupla
            var categories = _results.GroupBy(r => r.category);

            foreach (var category in categories)
            {
                string catName = category.Key;
                
                if (!_categoryFolds.ContainsKey(catName))
                    _categoryFolds[catName] = true;

                // Kategori başlığı
                EditorGUILayout.BeginVertical("box");
                
                int catErrors = category.Count(r => r.status == DiagnosticStatus.Error || r.status == DiagnosticStatus.Missing);
                int catWarnings = category.Count(r => r.status == DiagnosticStatus.Warning);
                string catIcon = catErrors > 0 ? "❌" : (catWarnings > 0 ? "⚠️" : "✅");
                
                _categoryFolds[catName] = EditorGUILayout.Foldout(_categoryFolds[catName], 
                    $"{catIcon} {catName} ({category.Count()})", true, _categoryStyle);

                if (_categoryFolds[catName])
                {
                    EditorGUI.indentLevel++;
                    
                    foreach (var result in category)
                    {
                        DrawResultItem(result);
                    }
                    
                    EditorGUI.indentLevel--;
                }

                EditorGUILayout.EndVertical();
                EditorGUILayout.Space(3);
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawResultItem(DiagnosticResult result)
        {
            EditorGUILayout.BeginHorizontal();

            // Status icon
            string icon = result.status switch
            {
                DiagnosticStatus.OK => "✅",
                DiagnosticStatus.Warning => "⚠️",
                DiagnosticStatus.Error => "❌",
                DiagnosticStatus.Missing => "🚫",
                _ => "❓"
            };

            GUIStyle style = result.status switch
            {
                DiagnosticStatus.OK => _statusOK,
                DiagnosticStatus.Warning => _statusWarning,
                _ => _statusError
            };

            EditorGUILayout.LabelField(icon, GUILayout.Width(25));
            EditorGUILayout.LabelField(result.name, style, GUILayout.Width(180));
            EditorGUILayout.LabelField(result.message, EditorStyles.wordWrappedMiniLabel);

            // Fix butonu
            if (result.fixMethod != null && result.status != DiagnosticStatus.OK)
            {
                if (GUILayout.Button("Düzelt", GUILayout.Width(60)))
                {
                    result.fixMethod.Invoke();
                    RunDiagnostics(); // Yeniden tara
                }
            }

            EditorGUILayout.EndHorizontal();
        }

        private void DrawFooter()
        {
            EditorGUILayout.Space(10);
            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("📋 Rapor Kopyala"))
            {
                GenerateFullReport();
            }

            if (GUILayout.Button("🗑️ Temizle"))
            {
                _results.Clear();
                _diagnosticsRan = false;
            }

            EditorGUILayout.EndHorizontal();
        }

        // ═══════════════════════════════════════════════════════════════════
        // DİAGNOSTİK KONTROLLER
        // ═══════════════════════════════════════════════════════════════════

        private void RunDiagnostics()
        {
            _results.Clear();

            CheckSceneHierarchy();
            CheckCoreSystems();
            CheckGameplaySystems();
            CheckUISystems();
            CheckCamera();
            CheckPrefabsAndReferences();
            CheckTagsAndLayers();
            CheckProjectStructure();

            _diagnosticsRan = true;
            _lastRunTime = DateTime.Now;

            Debug.Log($"[SparkShot Diagnostic] Tarama tamamlandı: {_results.Count} kontrol yapıldı");
        }

        // ═══════════════════════════════════════════════════════════════════
        // 1. SCENE HIERARCHY
        // ═══════════════════════════════════════════════════════════════════

        private void CheckSceneHierarchy()
        {
            string cat = "Scene Hierarchy";

            // SYSTEMS objesi
            var systems = GameObject.Find("SYSTEMS");
            if (systems != null)
            {
                _results.Add(new DiagnosticResult(cat, "SYSTEMS Object", 
                    DiagnosticStatus.OK, "Mevcut"));
            }
            else
            {
                _results.Add(new DiagnosticResult(cat, "SYSTEMS Object", 
                    DiagnosticStatus.Missing, "Bulunamadı - Manager'lar için gerekli",
                    "SYSTEMS objesi oluştur", CreateSystemsObject));
            }

            // Main Camera
            var mainCam = Camera.main;
            if (mainCam != null)
            {
                _results.Add(new DiagnosticResult(cat, "Main Camera", 
                    DiagnosticStatus.OK, $"Mevcut: {mainCam.gameObject.name}"));
            }
            else
            {
                _results.Add(new DiagnosticResult(cat, "Main Camera", 
                    DiagnosticStatus.Error, "MainCamera tag'li kamera bulunamadı",
                    "Main Camera oluştur", CreateMainCamera));
            }

            // EventSystem
            var eventSystem = FindObjectOfType<EventSystem>();
            if (eventSystem != null)
            {
                _results.Add(new DiagnosticResult(cat, "EventSystem", 
                    DiagnosticStatus.OK, "Mevcut"));
            }
            else
            {
                _results.Add(new DiagnosticResult(cat, "EventSystem", 
                    DiagnosticStatus.Error, "UI etkileşimi için gerekli",
                    "EventSystem oluştur", CreateEventSystem));
            }

            // Canvas
            var canvas = FindObjectOfType<Canvas>();
            if (canvas != null)
            {
                _results.Add(new DiagnosticResult(cat, "Canvas", 
                    DiagnosticStatus.OK, $"Mevcut: {canvas.gameObject.name}"));
                
                // Canvas Scaler kontrolü
                var scaler = canvas.GetComponent<CanvasScaler>();
                if (scaler != null && scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize)
                {
                    _results.Add(new DiagnosticResult(cat, "Canvas Scaler", 
                        DiagnosticStatus.OK, "ScaleWithScreenSize"));
                }
                else
                {
                    _results.Add(new DiagnosticResult(cat, "Canvas Scaler", 
                        DiagnosticStatus.Warning, "ScaleWithScreenSize önerilir",
                        "Scaler'ı düzelt", () => FixCanvasScaler(canvas)));
                }
            }
            else
            {
                _results.Add(new DiagnosticResult(cat, "Canvas", 
                    DiagnosticStatus.Error, "UI için gerekli"));
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // 2. CORE SYSTEMS
        // ═══════════════════════════════════════════════════════════════════

        private void CheckCoreSystems()
        {
            string cat = "Core Systems";

            // GameManager - Reflection ile bul
            CheckManagerByType(cat, "GameManager", "SparkShot.Core.GameManager");

            // InputManager
            CheckManagerByType(cat, "InputManager", "SparkShot.Input.InputManager");

            // EventBus (static class, dosya varlığını kontrol et)
            string eventBusPath = "Assets/_Game/Scripts/Core/EventBus.cs";
            if (System.IO.File.Exists(eventBusPath))
            {
                _results.Add(new DiagnosticResult(cat, "EventBus", 
                    DiagnosticStatus.OK, "Dosya mevcut"));
            }
            else
            {
                _results.Add(new DiagnosticResult(cat, "EventBus", 
                    DiagnosticStatus.Error, "EventBus.cs bulunamadı!"));
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // 3. GAMEPLAY SYSTEMS
        // ═══════════════════════════════════════════════════════════════════

        private void CheckGameplaySystems()
        {
            string cat = "Gameplay Systems";

            // SparkController
            CheckComponentByType(cat, "SparkController", "SparkShot.Gameplay.SparkController", true);

            // TheVoid
            CheckComponentByType(cat, "TheVoid", "SparkShot.Gameplay.TheVoid", true);

            // FlowLevelGenerator
            CheckManagerByType(cat, "FlowLevelGenerator", "SparkShot.Systems.FlowLevelGenerator");

            // GameBootstrapper
            CheckManagerByType(cat, "GameBootstrapper", "SparkShot.Systems.GameBootstrapper");

            // GameRestartManager
            CheckManagerByType(cat, "GameRestartManager", "SparkShot.Systems.GameRestartManager");

            // Planet'ler (en az 1 tane olmalı veya prefab)
            var planets = FindObjectsOfType<MonoBehaviour>()
                .Where(m => m.GetType().Name == "Planet").ToArray();
            
            if (planets.Length > 0)
            {
                _results.Add(new DiagnosticResult(cat, "Planets", 
                    DiagnosticStatus.OK, $"{planets.Length} gezegen sahnede"));
            }
            else
            {
                _results.Add(new DiagnosticResult(cat, "Planets", 
                    DiagnosticStatus.Warning, "Sahnede gezegen yok (Generator spawn edecek)"));
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // 4. UI SYSTEMS
        // ═══════════════════════════════════════════════════════════════════

        private void CheckUISystems()
        {
            string cat = "UI Systems";

            // HypernovaUIManager
            CheckManagerByType(cat, "HypernovaUIManager", "SparkShot.UI.HypernovaUIManager");

            // UI Panelleri
            string[] requiredPanels = { "MainMenuPanel", "GameUIPanel", "PausePanel", "GameOverPanel" };
            
            foreach (string panelName in requiredPanels)
            {
                var panel = GameObject.Find(panelName);
                if (panel != null)
                {
                    var cg = panel.GetComponent<CanvasGroup>();
                    if (cg != null)
                    {
                        _results.Add(new DiagnosticResult(cat, panelName, 
                            DiagnosticStatus.OK, "Panel + CanvasGroup mevcut"));
                    }
                    else
                    {
                        _results.Add(new DiagnosticResult(cat, panelName, 
                            DiagnosticStatus.Warning, "CanvasGroup eksik",
                            "CanvasGroup ekle", () => AddCanvasGroup(panel)));
                    }
                }
                else
                {
                    _results.Add(new DiagnosticResult(cat, panelName, 
                        DiagnosticStatus.Warning, "Panel bulunamadı"));
                }
            }

            // TextMeshPro kontrolü
            var tmpTexts = FindObjectsOfType<TMP_Text>();
            if (tmpTexts.Length > 0)
            {
                _results.Add(new DiagnosticResult(cat, "TextMeshPro", 
                    DiagnosticStatus.OK, $"{tmpTexts.Length} TMP_Text mevcut"));
            }
            else
            {
                _results.Add(new DiagnosticResult(cat, "TextMeshPro", 
                    DiagnosticStatus.Warning, "TMP_Text bulunamadı"));
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // 5. CAMERA
        // ═══════════════════════════════════════════════════════════════════

        private void CheckCamera()
        {
            string cat = "Camera";

            var mainCam = Camera.main;
            if (mainCam == null)
            {
                _results.Add(new DiagnosticResult(cat, "Camera Status", 
                    DiagnosticStatus.Error, "Main Camera bulunamadı"));
                return;
            }

            // Kamera controller kontrolü
            var allScripts = mainCam.GetComponents<MonoBehaviour>();
            MonoBehaviour cameraController = null;
            
            foreach (var script in allScripts)
            {
                string typeName = script.GetType().Name;
                if (typeName.Contains("Camera") && typeName.Contains("Controller"))
                {
                    cameraController = script;
                    break;
                }
            }

            if (cameraController != null)
            {
                _results.Add(new DiagnosticResult(cat, "Camera Controller", 
                    DiagnosticStatus.OK, $"{cameraController.GetType().Name} bağlı"));
            }
            else
            {
                // MasterCameraController ara
                var masterCam = FindObjectOfType<MonoBehaviour>();
                var types = AppDomain.CurrentDomain.GetAssemblies()
                    .SelectMany(a => {
                        try { return a.GetTypes(); }
                        catch { return new Type[0]; }
                    })
                    .Where(t => t.Name == "MasterCameraController" || t.Name == "HypernovaCameraController")
                    .ToArray();

                if (types.Length > 0)
                {
                    _results.Add(new DiagnosticResult(cat, "Camera Controller", 
                        DiagnosticStatus.Warning, "Controller sınıfı var ama kameraya bağlı değil",
                        "Controller ekle", () => AddCameraController(mainCam.gameObject)));
                }
                else
                {
                    _results.Add(new DiagnosticResult(cat, "Camera Controller", 
                        DiagnosticStatus.Error, "Camera controller script bulunamadı"));
                }
            }

            // Orthographic kontrolü
            if (mainCam.orthographic)
            {
                _results.Add(new DiagnosticResult(cat, "Projection", 
                    DiagnosticStatus.OK, $"Orthographic, Size: {mainCam.orthographicSize}"));
            }
            else
            {
                _results.Add(new DiagnosticResult(cat, "Projection", 
                    DiagnosticStatus.Warning, "2D oyun için Orthographic önerilir"));
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // 6. PREFABS & REFERENCES
        // ═══════════════════════════════════════════════════════════════════

        private void CheckPrefabsAndReferences()
        {
            string cat = "Prefabs & References";

            // FlowLevelGenerator prefab kontrolü
            var generator = FindObjectOfType<MonoBehaviour>();
            Type genType = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => {
                    try { return a.GetTypes(); }
                    catch { return new Type[0]; }
                })
                .FirstOrDefault(t => t.Name == "FlowLevelGenerator");

            if (genType != null)
            {
                var genInstance = FindObjectOfType(genType);
                if (genInstance != null)
                {
                    // Prefab alanlarını kontrol et
                    var fields = genType.GetFields(BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public)
                        .Where(f => f.FieldType == typeof(GameObject) && f.Name.Contains("Prefab"));

                    int nullPrefabs = 0;
                    int totalPrefabs = 0;

                    foreach (var field in fields)
                    {
                        totalPrefabs++;
                        var value = field.GetValue(genInstance);
                        if (value == null)
                            nullPrefabs++;
                    }

                    if (totalPrefabs > 0)
                    {
                        if (nullPrefabs == 0)
                        {
                            _results.Add(new DiagnosticResult(cat, "Generator Prefabs", 
                                DiagnosticStatus.OK, $"{totalPrefabs} prefab bağlı"));
                        }
                        else
                        {
                            _results.Add(new DiagnosticResult(cat, "Generator Prefabs", 
                                DiagnosticStatus.Error, $"{nullPrefabs}/{totalPrefabs} prefab eksik!"));
                        }
                    }
                }
            }

            // Spark referansı kontrolü
            var spark = FindObjectOfType<MonoBehaviour>();
            Type sparkType = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => {
                    try { return a.GetTypes(); }
                    catch { return new Type[0]; }
                })
                .FirstOrDefault(t => t.Name == "SparkController");

            if (sparkType != null)
            {
                var sparkInstance = FindObjectOfType(sparkType);
                if (sparkInstance != null)
                {
                    _results.Add(new DiagnosticResult(cat, "Spark", 
                        DiagnosticStatus.OK, "SparkController sahnede mevcut"));

                    // Rigidbody2D kontrolü
                    var go = (sparkInstance as MonoBehaviour).gameObject;
                    var rb = go.GetComponent<Rigidbody2D>();
                    if (rb != null)
                    {
                        _results.Add(new DiagnosticResult(cat, "Spark Rigidbody", 
                            DiagnosticStatus.OK, $"GravityScale: {rb.gravityScale}"));
                    }
                    else
                    {
                        _results.Add(new DiagnosticResult(cat, "Spark Rigidbody", 
                            DiagnosticStatus.Error, "Rigidbody2D eksik!"));
                    }
                }
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // 7. TAGS & LAYERS
        // ═══════════════════════════════════════════════════════════════════

        private void CheckTagsAndLayers()
        {
            string cat = "Tags & Layers";

            // Gerekli tag'ler
            string[] requiredTags = { "Player", "StartPlanet", "MainCamera" };
            
            foreach (string tag in requiredTags)
            {
                try
                {
                    GameObject.FindWithTag(tag);
                    
                    var obj = GameObject.FindWithTag(tag);
                    if (obj != null)
                    {
                        _results.Add(new DiagnosticResult(cat, $"Tag: {tag}", 
                            DiagnosticStatus.OK, $"Kullanılıyor: {obj.name}"));
                    }
                    else
                    {
                        _results.Add(new DiagnosticResult(cat, $"Tag: {tag}", 
                            DiagnosticStatus.Warning, "Tag var ama kullanan obje yok"));
                    }
                }
                catch
                {
                    _results.Add(new DiagnosticResult(cat, $"Tag: {tag}", 
                        DiagnosticStatus.Error, "Tag tanımlı değil!"));
                }
            }

            // Layer kontrolü
            int planetLayer = LayerMask.NameToLayer("Planet");
            if (planetLayer != -1)
            {
                _results.Add(new DiagnosticResult(cat, "Layer: Planet", 
                    DiagnosticStatus.OK, $"Layer {planetLayer}"));
            }
            else
            {
                _results.Add(new DiagnosticResult(cat, "Layer: Planet", 
                    DiagnosticStatus.Warning, "Planet layer tanımlı değil (opsiyonel)"));
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // 8. PROJECT STRUCTURE
        // ═══════════════════════════════════════════════════════════════════

        private void CheckProjectStructure()
        {
            string cat = "Project Structure";

            // Klasör yapısı
            string[] requiredFolders = 
            {
                "Assets/_Game/Scripts/Core",
                "Assets/_Game/Scripts/Gameplay",
                "Assets/_Game/Scripts/Systems",
                "Assets/_Game/Scripts/UI",
                "Assets/_Game/Scripts/Input"
            };

            foreach (string folder in requiredFolders)
            {
                if (System.IO.Directory.Exists(folder))
                {
                    int fileCount = System.IO.Directory.GetFiles(folder, "*.cs").Length;
                    _results.Add(new DiagnosticResult(cat, folder.Split('/').Last(), 
                        DiagnosticStatus.OK, $"{fileCount} C# dosyası"));
                }
                else
                {
                    _results.Add(new DiagnosticResult(cat, folder.Split('/').Last(), 
                        DiagnosticStatus.Missing, "Klasör bulunamadı",
                        "Klasör oluştur", () => CreateFolder(folder)));
                }
            }

            // Kritik dosyalar
            string[] criticalFiles = 
            {
                "Assets/_Game/Scripts/Core/EventBus.cs",
                "Assets/_Game/Scripts/Core/GameManager.cs",
                "Assets/_Game/Scripts/Gameplay/Spark/SparkController.cs"
            };

            foreach (string file in criticalFiles)
            {
                string fileName = System.IO.Path.GetFileName(file);
                if (System.IO.File.Exists(file))
                {
                    _results.Add(new DiagnosticResult(cat, fileName, 
                        DiagnosticStatus.OK, "Dosya mevcut"));
                }
                else
                {
                    // Alternatif konum ara
                    string altPath = FindFileInProject(fileName);
                    if (!string.IsNullOrEmpty(altPath))
                    {
                        _results.Add(new DiagnosticResult(cat, fileName, 
                            DiagnosticStatus.Warning, $"Farklı konumda: {altPath}"));
                    }
                    else
                    {
                        _results.Add(new DiagnosticResult(cat, fileName, 
                            DiagnosticStatus.Error, "Kritik dosya bulunamadı!"));
                    }
                }
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // YARDIMCI METODLAR
        // ═══════════════════════════════════════════════════════════════════

        private void CheckManagerByType(string category, string displayName, string fullTypeName)
        {
            Type type = GetTypeByName(fullTypeName);
            
            if (type != null)
            {
                var instance = FindObjectOfType(type);
                if (instance != null)
                {
                    _results.Add(new DiagnosticResult(category, displayName, 
                        DiagnosticStatus.OK, "Sahnede mevcut"));
                }
                else
                {
                    _results.Add(new DiagnosticResult(category, displayName, 
                        DiagnosticStatus.Error, "Sınıf var ama sahnede yok",
                        "Oluştur", () => CreateManager(type, displayName)));
                }
            }
            else
            {
                _results.Add(new DiagnosticResult(category, displayName, 
                    DiagnosticStatus.Missing, "Sınıf bulunamadı"));
            }
        }

        private void CheckComponentByType(string category, string displayName, string fullTypeName, bool required)
        {
            Type type = GetTypeByName(fullTypeName);
            
            if (type != null)
            {
                var instance = FindObjectOfType(type);
                if (instance != null)
                {
                    _results.Add(new DiagnosticResult(category, displayName, 
                        DiagnosticStatus.OK, "Sahnede mevcut"));
                }
                else
                {
                    _results.Add(new DiagnosticResult(category, displayName, 
                        required ? DiagnosticStatus.Error : DiagnosticStatus.Warning, 
                        "Sahnede bulunamadı"));
                }
            }
            else
            {
                _results.Add(new DiagnosticResult(category, displayName, 
                    DiagnosticStatus.Missing, "Sınıf bulunamadı"));
            }
        }

        private Type GetTypeByName(string fullTypeName)
        {
            return AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => {
                    try { return a.GetTypes(); }
                    catch { return new Type[0]; }
                })
                .FirstOrDefault(t => t.FullName == fullTypeName);
        }

        private string FindFileInProject(string fileName)
        {
            string[] files = System.IO.Directory.GetFiles("Assets", fileName, System.IO.SearchOption.AllDirectories);
            return files.Length > 0 ? files[0] : null;
        }

        // ═══════════════════════════════════════════════════════════════════
        // FIX METODLARI
        // ═══════════════════════════════════════════════════════════════════

        private void RunAllFixes()
        {
            RunDiagnostics();

            int fixCount = 0;
            foreach (var result in _results)
            {
                if (result.fixMethod != null && result.status != DiagnosticStatus.OK)
                {
                    try
                    {
                        result.fixMethod.Invoke();
                        fixCount++;
                    }
                    catch (Exception e)
                    {
                        Debug.LogError($"[Diagnostic] Fix hatası ({result.name}): {e.Message}");
                    }
                }
            }

            Debug.Log($"[SparkShot Diagnostic] {fixCount} düzeltme uygulandı");
            RunDiagnostics(); // Yeniden tara
        }

        private void CreateSystemsObject()
        {
            var systems = new GameObject("SYSTEMS");
            Undo.RegisterCreatedObjectUndo(systems, "Create SYSTEMS");
            Debug.Log("[Diagnostic] SYSTEMS objesi oluşturuldu");
        }

        private void CreateMainCamera()
        {
            var camGO = new GameObject("Main Camera");
            var cam = camGO.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            camGO.tag = "MainCamera";
            camGO.AddComponent<AudioListener>();
            Undo.RegisterCreatedObjectUndo(camGO, "Create Main Camera");
            Debug.Log("[Diagnostic] Main Camera oluşturuldu");
        }

        private void CreateEventSystem()
        {
            var esGO = new GameObject("EventSystem");
            esGO.AddComponent<EventSystem>();
            esGO.AddComponent<StandaloneInputModule>();
            Undo.RegisterCreatedObjectUndo(esGO, "Create EventSystem");
            Debug.Log("[Diagnostic] EventSystem oluşturuldu");
        }

        private void FixCanvasScaler(Canvas canvas)
        {
            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null)
                scaler = canvas.gameObject.AddComponent<CanvasScaler>();

            Undo.RecordObject(scaler, "Fix Canvas Scaler");
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            Debug.Log("[Diagnostic] Canvas Scaler düzeltildi");
        }

        private void AddCanvasGroup(GameObject panel)
        {
            Undo.AddComponent<CanvasGroup>(panel);
            Debug.Log($"[Diagnostic] CanvasGroup eklendi: {panel.name}");
        }

        private void AddCameraController(GameObject camGO)
        {
            Type controllerType = GetTypeByName("SparkShot.Systems.MasterCameraController");
            if (controllerType == null)
                controllerType = GetTypeByName("SparkShot.Systems.HypernovaCameraController");

            if (controllerType != null)
            {
                Undo.AddComponent(camGO, controllerType);
                Debug.Log($"[Diagnostic] Camera Controller eklendi: {controllerType.Name}");
            }
            else
            {
                Debug.LogError("[Diagnostic] Camera controller sınıfı bulunamadı!");
            }
        }

        private void CreateManager(Type type, string name)
        {
            var systems = GameObject.Find("SYSTEMS");
            if (systems == null)
            {
                systems = new GameObject("SYSTEMS");
                Undo.RegisterCreatedObjectUndo(systems, "Create SYSTEMS");
            }

            var go = new GameObject(name);
            go.transform.SetParent(systems.transform);
            Undo.AddComponent(go, type);
            Debug.Log($"[Diagnostic] {name} oluşturuldu");
        }

        private void CreateFolder(string path)
        {
            System.IO.Directory.CreateDirectory(path);
            AssetDatabase.Refresh();
            Debug.Log($"[Diagnostic] Klasör oluşturuldu: {path}");
        }

        // ═══════════════════════════════════════════════════════════════════
        // RAPOR
        // ═══════════════════════════════════════════════════════════════════

        private void GenerateFullReport()
        {
            var sb = new System.Text.StringBuilder();
            
            sb.AppendLine("═══════════════════════════════════════════════════════════════");
            sb.AppendLine("SPARKSHOT DIAGNOSTIC REPORT");
            sb.AppendLine($"Tarih: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine("═══════════════════════════════════════════════════════════════");
            sb.AppendLine();

            int ok = _results.Count(r => r.status == DiagnosticStatus.OK);
            int warn = _results.Count(r => r.status == DiagnosticStatus.Warning);
            int err = _results.Count(r => r.status == DiagnosticStatus.Error || r.status == DiagnosticStatus.Missing);

            sb.AppendLine($"ÖZET: ✅ {ok} OK | ⚠️ {warn} Warning | ❌ {err} Error");
            sb.AppendLine();

            var categories = _results.GroupBy(r => r.category);
            foreach (var cat in categories)
            {
                sb.AppendLine($"━━━ {cat.Key} ━━━");
                foreach (var r in cat)
                {
                    string icon = r.status switch
                    {
                        DiagnosticStatus.OK => "✅",
                        DiagnosticStatus.Warning => "⚠️",
                        _ => "❌"
                    };
                    sb.AppendLine($"  {icon} {r.name}: {r.message}");
                }
                sb.AppendLine();
            }

            string report = sb.ToString();
            EditorGUIUtility.systemCopyBuffer = report;
            Debug.Log("[SparkShot Diagnostic] Rapor panoya kopyalandı!");
            Debug.Log(report);
        }
    }
}
#endif