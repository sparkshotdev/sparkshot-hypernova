using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal; // URP için
using System.Collections;

/// <summary>
/// Post-Processing efektlerini dinamik kontrol eder.
/// URP Volume sistemiyle çalışır.
/// </summary>
public class PostProcessController : MonoBehaviour
{
    [Header("=== REFERANSLAR ===")]
    [SerializeField] private Volume globalVolume;
    [SerializeField] private Camera mainCamera;

    [Header("=== FLASH OVERLAY ===")]
    [SerializeField] private SpriteRenderer flashOverlay; // Tam ekran beyaz sprite

    // Volume Override referansları
    private Bloom bloom;
    private Vignette vignette;
    private ChromaticAberration chromatic;
    private ColorAdjustments colorAdjustments;

    // Kamera başlangıç değerleri
    private float originalOrthoSize;
    private float originalFOV;

    // Coroutine takibi
    private Coroutine zoomCoroutine;
    private Coroutine chromaticCoroutine;
    private Coroutine vignetteCoroutine;

    private void Start()
    {
        InitializeVolume();
        InitializeCamera();
        InitializeFlashOverlay();
    }

    private void InitializeVolume()
    {
        if (globalVolume == null)
        {
           globalVolume = FindFirstObjectByType<Volume>();
        }

        if (globalVolume != null && globalVolume.profile != null)
        {
            globalVolume.profile.TryGet(out bloom);
            globalVolume.profile.TryGet(out vignette);
            globalVolume.profile.TryGet(out chromatic);
            globalVolume.profile.TryGet(out colorAdjustments);
        }
    }

    private void InitializeCamera()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (mainCamera.orthographic)
            originalOrthoSize = mainCamera.orthographicSize;
        else
            originalFOV = mainCamera.fieldOfView;
    }

    private void InitializeFlashOverlay()
    {
        if (flashOverlay == null)
        {
            // Dinamik oluştur
            GameObject flashObj = new GameObject("FlashOverlay");
            flashObj.transform.SetParent(mainCamera.transform);
            flashObj.transform.localPosition = new Vector3(0, 0, 1);
            
            flashOverlay = flashObj.AddComponent<SpriteRenderer>();
            flashOverlay.sprite = CreateWhiteSprite();
            flashOverlay.sortingOrder = 9999;
            flashOverlay.color = Color.clear;
            
            // Ekranı kaplasın
            flashObj.transform.localScale = new Vector3(50, 50, 1);
        }
    }

    private Sprite CreateWhiteSprite()
    {
        Texture2D tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 1, 1), Vector2.one * 0.5f);
    }

    #region === ZOOM EFEKTLER ===

    /// <summary>
    /// Anlık zoom punch (fırlatma/sekme anında)
    /// </summary>
    public void PunchZoom(float amount, float duration)
    {
        if (zoomCoroutine != null)
            StopCoroutine(zoomCoroutine);
        zoomCoroutine = StartCoroutine(PunchZoomRoutine(amount, duration));
    }

    private IEnumerator PunchZoomRoutine(float amount, float duration)
    {
        float elapsed = 0f;
        float originalSize = mainCamera.orthographic ? 
            mainCamera.orthographicSize : mainCamera.fieldOfView;
        float targetSize = originalSize * (1f + amount);

        // Zoom yap
        while (elapsed < duration * 0.3f)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / (duration * 0.3f);
            float size = Mathf.Lerp(originalSize, targetSize, t);
            SetCameraSize(size);
            yield return null;
        }

        // Geri dön
        elapsed = 0f;
        while (elapsed < duration * 0.7f)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / (duration * 0.7f);
            float size = Mathf.Lerp(targetSize, originalSize, EaseOutElastic(t));
            SetCameraSize(size);
            yield return null;
        }

        SetCameraSize(originalSize);
        zoomCoroutine = null;
    }

    private void SetCameraSize(float size)
    {
        if (mainCamera.orthographic)
            mainCamera.orthographicSize = size;
        else
            mainCamera.fieldOfView = size;
    }

    #endregion

    #region === CHROMATIC ABERRATION ===

    public void ChromaticPunch(float intensity, float duration)
    {
        if (chromatic == null) return;
        
        if (chromaticCoroutine != null)
            StopCoroutine(chromaticCoroutine);
        chromaticCoroutine = StartCoroutine(ChromaticPunchRoutine(intensity, duration));
    }

    private IEnumerator ChromaticPunchRoutine(float intensity, float duration)
    {
        chromatic.active = true;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            chromatic.intensity.value = Mathf.Lerp(intensity, 0f, t);
            yield return null;
        }

        chromatic.intensity.value = 0f;
        chromaticCoroutine = null;
    }

    #endregion

    #region === VIGNETTE ===

    public void VignettePulse(float intensity, float duration)
    {
        if (vignette == null) return;
        
        if (vignetteCoroutine != null)
            StopCoroutine(vignetteCoroutine);
        vignetteCoroutine = StartCoroutine(VignettePulseRoutine(intensity, duration));
    }

    private IEnumerator VignettePulseRoutine(float intensity, float duration)
    {
        vignette.active = true;
        float originalIntensity = vignette.intensity.value;
        float elapsed = 0f;

        // Pulse up
        while (elapsed < duration * 0.3f)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / (duration * 0.3f);
            vignette.intensity.value = Mathf.Lerp(originalIntensity, intensity, t);
            yield return null;
        }

        // Pulse down
        elapsed = 0f;
        while (elapsed < duration * 0.7f)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / (duration * 0.7f);
            vignette.intensity.value = Mathf.Lerp(intensity, originalIntensity, t);
            yield return null;
        }

        vignette.intensity.value = originalIntensity;
        vignetteCoroutine = null;
    }

    /// <summary>
    /// Void yaklaşırken sürekli vignette
    /// </summary>
    public void SetDangerVignette(float intensity)
    {
        if (vignette == null) return;
        vignette.active = true;
        vignette.intensity.value = intensity;
        vignette.color.value = Color.Lerp(Color.black, new Color(0.3f, 0, 0), intensity);
    }

    #endregion

    #region === RENK AYARLARI ===

    public void SetDangerTint(float intensity)
    {
        if (colorAdjustments == null) return;
        colorAdjustments.active = true;
        colorAdjustments.colorFilter.value = Color.Lerp(Color.white, new Color(1f, 0.8f, 0.8f), intensity);
    }

    #endregion

    #region === FLASH SCREEN ===

    public void FlashScreen(Color color, float duration)
    {
        StartCoroutine(FlashRoutine(color, duration));
    }

    private IEnumerator FlashRoutine(Color color, float duration)
    {
        flashOverlay.color = color;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime; // Pause'da bile çalışsın
            float t = elapsed / duration;
            flashOverlay.color = Color.Lerp(color, Color.clear, t);
            yield return null;
        }

        flashOverlay.color = Color.clear;
    }

    #endregion

    #region === YARDIMCI FONKSİYONLAR ===

    private float EaseOutElastic(float t)
    {
        float c4 = (2f * Mathf.PI) / 3f;
        return t == 0 ? 0 : t == 1 ? 1 : 
            Mathf.Pow(2, -10 * t) * Mathf.Sin((t * 10f - 0.75f) * c4) + 1;
    }

    #endregion
}