// ============================================================================
// SPARKSHOT: HYPERNOVA - OBELISK STUDIOS
// UIJuice.cs - UI Animasyon Yardımcı Sınıfı (FNF Tarzı Efektler)
// Versiyon: 1.0.0 | Tarih: 24.01.2026
// ============================================================================

using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

namespace SparkShot.UI
{
    /// <summary>
    /// UI elemanlarına "Juice" (canlılık) efektleri ekleyen statik yardımcı sınıf.
    /// Friday Night Funkin' tarzı punch ve renk geçişi animasyonları sağlar.
    /// 
    /// Kullanım:
    /// UIJuice.PunchScale(myButton.transform);
    /// UIJuice.SmoothColor(myText, Color.red);
    /// </summary>
    public static class UIJuice
    {
        // =====================================================================
        // Static class'lar MonoBehaviour olmadığı için Coroutine başlatamazlar.
        // Bu sorunu çözmek için gizli bir "Runner" GameObject oluşturuyoruz.
        // Bu GameObject sahneler arası korunur (DontDestroyOnLoad).
        // =====================================================================
        
        private static JuiceRunner _runner;
        
        /// <summary>
        /// Lazy initialization ile Runner'ı oluşturur veya mevcut olanı döndürür.
        /// </summary>
        private static JuiceRunner Runner
        {
            get
            {
                if (_runner == null)
                {
                    // Gizli bir GameObject oluştur
                    GameObject go = new GameObject("[UIJuice Runner]");
                    _runner = go.AddComponent<JuiceRunner>();
                    
                    // Sahne değişimlerinde yok olmasın
                    Object.DontDestroyOnLoad(go);
                    
                    // Hierarchy'de gizle (opsiyonel, düzeni bozmamak için)
                    go.hideFlags = HideFlags.HideInHierarchy;
                }
                return _runner;
            }
        }

        // =====================================================================
        // PUBLIC API - Dışarıdan çağrılacak metotlar
        // =====================================================================

        /// <summary>
        /// Transform'u büyütüp tekrar orijinal boyutuna küçültür (Punch efekti).
        /// FNF'deki nota vuruşlarındaki "boing" hissi gibi.
        /// </summary>
        /// <param name="target">Animasyon uygulanacak Transform</param>
        /// <param name="punchAmount">Büyüme çarpanı (1.0 = değişim yok, 1.5 = %50 büyüme)</param>
        /// <param name="duration">Toplam animasyon süresi (saniye)</param>
        /// <returns>Başlatılan Coroutine referansı (gerekirse durdurmak için)</returns>
        public static Coroutine PunchScale(Transform target, float punchAmount = 1.3f, float duration = 0.15f)
        {
            // Null kontrolü - hata vermeden sessizce çık
            if (target == null) 
            {
                Debug.LogWarning("[UIJuice] PunchScale: Target null!");
                return null;
            }
            
            // Önceki animasyonu durdur (üst üste binmeyi önle)
            Runner.StopCoroutineForTarget(target);
            
            return Runner.RunCoroutine(target, PunchScaleRoutine(target, punchAmount, duration));
        }

        /// <summary>
        /// Unity UI Graphic (Image, Button vb.) rengini yumuşakça değiştirir.
        /// </summary>
        /// <param name="target">Rengi değiştirilecek UI elementi</param>
        /// <param name="targetColor">Hedef renk</param>
        /// <param name="duration">Geçiş süresi (saniye)</param>
        public static Coroutine SmoothColor(Graphic target, Color targetColor, float duration = 0.3f)
        {
            if (target == null)
            {
                Debug.LogWarning("[UIJuice] SmoothColor: Target null!");
                return null;
            }
            
            return Runner.StartCoroutine(SmoothColorGraphicRoutine(target, targetColor, duration));
        }

        /// <summary>
        /// TextMeshPro text rengini yumuşakça değiştirir.
        /// TMP_Text ayrı bir sınıf olduğu için ayrı overload gerekiyor.
        /// </summary>
        /// <param name="target">Rengi değiştirilecek TMP text</param>
        /// <param name="targetColor">Hedef renk</param>
        /// <param name="duration">Geçiş süresi (saniye)</param>
        public static Coroutine SmoothColor(TMP_Text target, Color targetColor, float duration = 0.3f)
        {
            if (target == null)
            {
                Debug.LogWarning("[UIJuice] SmoothColor (TMP): Target null!");
                return null;
            }
            
            return Runner.StartCoroutine(SmoothColorTMPRoutine(target, targetColor, duration));
        }

        /// <summary>
        /// Hem punch hem de renk değişimi aynı anda yapar.
        /// FNF zorluk seçimindeki animasyon için ideal.
        /// </summary>
        public static void PunchAndColor(Transform target, TMP_Text text, Color color, 
                                          float punchAmount = 1.3f, float duration = 0.2f)
        {
            PunchScale(target, punchAmount, duration);
            if (text != null)
                SmoothColor(text, color, duration);
        }

        // =====================================================================
        // COROUTINE İMPLEMENTASYONLARI
        // =====================================================================

        /// <summary>
        /// Punch Scale animasyonu.
        /// İki fazdan oluşur: Büyüme (hızlı) ve Küçülme (yavaş, bounce ile)
        /// </summary>
        private static IEnumerator PunchScaleRoutine(Transform target, float punchAmount, float duration)
        {
            // Orijinal scale'i kaydet (animasyon bitince buraya dönecek)
            Vector3 originalScale = target.localScale;
            Vector3 punchedScale = originalScale * punchAmount;
            
            // === FAZ 1: BÜYÜME (Punch Up) ===
            // Toplam sürenin %30'unda hızlıca büyü
            float growDuration = duration * 0.3f;
            float elapsed = 0f;
            
            while (elapsed < growDuration)
            {
                // Time.unscaledDeltaTime kullanıyoruz çünkü:
                // Pause menüsünde Time.timeScale = 0 olsa bile animasyon çalışsın
                elapsed += Time.unscaledDeltaTime;
                
                // Normalize edilmiş zaman (0-1 arası)
                float t = elapsed / growDuration;
                
                // Ease Out Quad: Hızlı başla, yavaş bitir
                // Formül: 1 - (1-t)^2
                t = 1f - (1f - t) * (1f - t);
                
                target.localScale = Vector3.LerpUnclamped(originalScale, punchedScale, t);
                yield return null;
            }
            
            // === FAZ 2: KÜÇÜLME (Punch Down with Bounce) ===
            // Toplam sürenin %70'inde yavaşça küçül (daha tatmin edici his)
            float shrinkDuration = duration * 0.7f;
            elapsed = 0f;
            
            while (elapsed < shrinkDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / shrinkDuration;
                
                // Ease Out Back: Biraz overshoot yapıp geri döner (bounce hissi)
                // Bu FNF'deki o "zıplama" hissini verir
                float overshoot = 1.70158f;
                t = 1f + (overshoot + 1f) * Mathf.Pow(t - 1f, 3f) + overshoot * Mathf.Pow(t - 1f, 2f);
                
                target.localScale = Vector3.LerpUnclamped(punchedScale, originalScale, t);
                yield return null;
            }
            
            // Animasyon bitince kesin olarak orijinal scale'e dön
            target.localScale = originalScale;
        }

        /// <summary>
        /// Unity UI Graphic için renk geçişi.
        /// </summary>
        private static IEnumerator SmoothColorGraphicRoutine(Graphic target, Color targetColor, float duration)
        {
            Color startColor = target.color;
            float elapsed = 0f;
            
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / duration;
                
                // Ease In Out Sine: Yumuşak başla, yumuşak bitir
                // Renk geçişleri için en doğal görünen easing
                t = -(Mathf.Cos(Mathf.PI * t) - 1f) / 2f;
                
                target.color = Color.Lerp(startColor, targetColor, t);
                yield return null;
            }
            
            target.color = targetColor;
        }

        /// <summary>
        /// TextMeshPro için renk geçişi.
        /// </summary>
        private static IEnumerator SmoothColorTMPRoutine(TMP_Text target, Color targetColor, float duration)
        {
            Color startColor = target.color;
            float elapsed = 0f;
            
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / duration;
                
                // Ease In Out Sine
                t = -(Mathf.Cos(Mathf.PI * t) - 1f) / 2f;
                
                target.color = Color.Lerp(startColor, targetColor, t);
                yield return null;
            }
            
            target.color = targetColor;
        }

        // =====================================================================
        // HELPER CLASS - Coroutine Runner
        // =====================================================================
        
        /// <summary>
        /// Coroutine'leri çalıştırmak için gizli MonoBehaviour.
        /// Aynı Transform üzerinde çakışan animasyonları yönetir.
        /// </summary>
        private class JuiceRunner : MonoBehaviour 
        {
            // Transform başına aktif coroutine'leri takip et
            private System.Collections.Generic.Dictionary<Transform, Coroutine> _activeCoroutines 
                = new System.Collections.Generic.Dictionary<Transform, Coroutine>();

            /// <summary>
            /// Belirli bir Transform için önceki coroutine'i durdur.
            /// </summary>
            public void StopCoroutineForTarget(Transform target)
            {
                if (_activeCoroutines.TryGetValue(target, out Coroutine active))
                {
                    if (active != null)
                        StopCoroutine(active);
                    _activeCoroutines.Remove(target);
                }
            }

            /// <summary>
            /// Coroutine'i başlat ve takip et.
            /// </summary>
            public Coroutine RunCoroutine(Transform target, IEnumerator routine)
            {
                Coroutine co = StartCoroutine(routine);
                _activeCoroutines[target] = co;
                return co;
            }
        }
    }
}