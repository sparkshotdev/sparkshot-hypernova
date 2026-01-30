// Assets/_Game/Scripts/Editor/PlanetPrefabCreator.cs
#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using SparkShot.Core;
using SparkShot.Gameplay;

public class PlanetPrefabCreator : EditorWindow
{
    [MenuItem("SparkShot/🌍 Create All Planet Prefabs")]
    public static void CreateAllPrefabs()
    {
        // ÖNCE TAG OLUŞTUR!
        EnsurePlanetTagExists();
        
        string basePath = "Assets/_Game/Prefabs/Planets";
        
        // Klasör oluştur
        CreateFolderIfNeeded(basePath);

        // Tüm prefabları oluştur
        CreatePlanetPrefab(basePath, "Planet_Safe", PlanetType.Normal, 
            new Color(0.3f, 0.8f, 1f), 1.5f, 2.5f, 2f);
        
        CreatePlanetPrefab(basePath, "Planet_Bouncer", PlanetType.Bouncer, 
            new Color(1f, 0.9f, 0.2f), 1.3f, 2.2f, 1.8f);
        
        CreatePlanetPrefab(basePath, "Planet_Void", PlanetType.Void, 
            new Color(0.8f, 0.2f, 0.3f), 1.5f, 2.5f, 2f);
        
        CreatePlanetPrefab(basePath, "Planet_Ice", PlanetType.Ice, 
            new Color(0.7f, 0.95f, 1f), 1.6f, 2.6f, 2.2f);
        
        CreatePlanetPrefab(basePath, "Planet_Lava", PlanetType.Lava, 
            new Color(1f, 0.4f, 0.1f), 1.4f, 2.4f, 1.9f);
        
        CreatePlanetPrefab(basePath, "Planet_Reward", PlanetType.Normal, 
            new Color(1f, 0.8f, 0.2f), 1.2f, 2.0f, 1.5f);
        
        CreatePlanetPrefab(basePath, "Planet_Checkpoint", PlanetType.Normal, 
            new Color(0.2f, 1f, 0.5f), 1.8f, 2.8f, 2.5f);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("✅ [PlanetPrefabCreator] Tüm planet prefabları oluşturuldu: " + basePath);
        
        EditorUtility.DisplayDialog("Prefablar Oluşturuldu!", 
            $"7 adet planet prefabı oluşturuldu:\n\n" +
            "• Planet_Safe (Mavi)\n" +
            "• Planet_Bouncer (Sarı)\n" +
            "• Planet_Void (Kırmızı)\n" +
            "• Planet_Ice (Açık Mavi)\n" +
            "• Planet_Lava (Turuncu)\n" +
            "• Planet_Reward (Altın)\n" +
            "• Planet_Checkpoint (Yeşil)\n\n" +
            $"Konum: {basePath}", 
            "Harika!");
    }

    private static void EnsurePlanetTagExists()
    {
        SerializedObject tagManager = new SerializedObject(
            AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        
        SerializedProperty tagsProp = tagManager.FindProperty("tags");

        bool found = false;
        for (int i = 0; i < tagsProp.arraySize; i++)
        {
            if (tagsProp.GetArrayElementAtIndex(i).stringValue == "Planet")
            {
                found = true;
                break;
            }
        }

        if (!found)
        {
            tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
            tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = "Planet";
            tagManager.ApplyModifiedProperties();
            Debug.Log("✅ 'Planet' tag oluşturuldu!");
        }
    }

    private static void CreateFolderIfNeeded(string path)
    {
        string[] folders = path.Split('/');
        string currentPath = folders[0];

        for (int i = 1; i < folders.Length; i++)
        {
            string newPath = currentPath + "/" + folders[i];
            if (!AssetDatabase.IsValidFolder(newPath))
            {
                AssetDatabase.CreateFolder(currentPath, folders[i]);
            }
            currentPath = newPath;
        }
    }

    private static void CreatePlanetPrefab(string path, string name, PlanetType type, 
        Color color, float orbitRadius, float catchRadius, float scale)
    {
        // Ana GameObject
        GameObject planet = new GameObject(name);

        // === SPRITE RENDERER ===
        SpriteRenderer sr = planet.AddComponent<SpriteRenderer>();
        sr.sprite = GetOrCreateCircleSprite();
        sr.color = color;
        sr.sortingOrder = 10;

        // === GLOW CHILD ===
        GameObject glow = new GameObject("Glow");
        glow.transform.SetParent(planet.transform);
        glow.transform.localPosition = Vector3.zero;
        glow.transform.localScale = Vector3.one * 1.5f;
        
        SpriteRenderer glowSR = glow.AddComponent<SpriteRenderer>();
        glowSR.sprite = GetOrCreateCircleSprite();
        Color glowColor = color;
        glowColor.a = 0.2f;
        glowSR.color = glowColor;
        glowSR.sortingOrder = 9;

        // === COLLIDER ===
        CircleCollider2D col = planet.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = catchRadius / scale;

        // === PLANET COMPONENT ===
        Planet planetComp = planet.AddComponent<Planet>();
        planetComp.SetPlanetType(type);

        // === SCALE ===
        planet.transform.localScale = Vector3.one * scale;

        // === TAG (Güvenli şekilde) ===
        try
        {
            planet.tag = "Planet";
        }
        catch
        {
            Debug.LogWarning($"Tag 'Planet' bulunamadı, 'Untagged' kullanılıyor: {name}");
        }

        // === PREFAB OLARAK KAYDET ===
        string prefabPath = $"{path}/{name}.prefab";
        
        // Eski prefab varsa sil
        if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null)
        {
            AssetDatabase.DeleteAsset(prefabPath);
        }
        
        PrefabUtility.SaveAsPrefabAsset(planet, prefabPath);

        // Sahnedekini sil
        Object.DestroyImmediate(planet);

        Debug.Log($"  → {name} oluşturuldu ({type})");
    }

    private static Sprite GetOrCreateCircleSprite()
    {
        // Unity'nin default sprite'larını ara
        Sprite[] allSprites = Resources.FindObjectsOfTypeAll<Sprite>();
        foreach (var sprite in allSprites)
        {
            if (sprite.name == "Knob" || sprite.name == "Circle" || sprite.name == "UISprite")
                return sprite;
        }

        // Yoksa oluştur
        int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;

        Color[] colors = new Color[size * size];
        Vector2 center = new Vector2(size / 2f, size / 2f);
        float radius = size / 2f - 2f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), center);
                if (dist < radius)
                {
                    float alpha = Mathf.Clamp01((radius - dist) / 2f);
                    colors[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
                else
                {
                    colors[y * size + x] = Color.clear;
                }
            }
        }

        tex.SetPixels(colors);
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * 0.5f, 100f);
    }

    [MenuItem("SparkShot/🔧 Setup Planet Tag")]
    public static void SetupPlanetTag()
    {
        EnsurePlanetTagExists();
        EditorUtility.DisplayDialog("Tag Oluşturuldu", "'Planet' tag'i hazır!", "Tamam");
    }

    [MenuItem("SparkShot/🗑️ Delete Old Planet Prefabs")]
    public static void DeleteOldPrefabs()
    {
        // Bozuk prefab'ları sil
        string[] pathsToDelete = new string[]
        {
            "Assets/_Game/Prefabs/Planets.prefab",
            "Assets/_Game/Prefabs/Planet_Normal.prefab",
            "Assets/_Game/Prefabs/Planet_Bouncer.prefab",
            "Assets/_Game/Prefabs/Planet_Void.prefab"
        };

        foreach (string path in pathsToDelete)
        {
            if (AssetDatabase.LoadAssetAtPath<Object>(path) != null)
            {
                AssetDatabase.DeleteAsset(path);
                Debug.Log($"Silindi: {path}");
            }
        }

        // Planets klasörünü temizle
        string folderPath = "Assets/_Game/Prefabs/Planets";
        if (AssetDatabase.IsValidFolder(folderPath))
        {
            string[] files = AssetDatabase.FindAssets("", new[] { folderPath });
            foreach (string guid in files)
            {
                string filePath = AssetDatabase.GUIDToAssetPath(guid);
                AssetDatabase.DeleteAsset(filePath);
                Debug.Log($"Silindi: {filePath}");
            }
        }

        AssetDatabase.Refresh();
        Debug.Log("✅ Eski prefablar temizlendi!");
        
        EditorUtility.DisplayDialog("Temizlik Tamamlandı", 
            "Eski prefablar silindi.\n\nŞimdi 'Create All Planet Prefabs' çalıştırabilirsiniz.", 
            "Tamam");
    }
}
#endif