// ═══════════════════════════════════════════════════════════════════════════
// DOSYA: Assets/_Game/Scripts/UI/DifficultySelector.cs
// PROJE: SparkShot: Hypernova
// AÇIKLAMA: FNF tarzı ok tuşlarıyla zorluk seçimi
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using SparkShot.Core;
using SparkShot.Systems.Difficulty;

namespace SparkShot.UI
{
    /// <summary>
    /// FNF tarzı zorluk seçici
    /// Sol/Sağ ok tuşları veya butonlarla zorluk değiştirme
    /// </summary>
    public class DifficultySelector : MonoBehaviour
    {
        #region === REFERANSLAR ===

        [Header("=== UI REFERANSLARI ===")]
        [SerializeField] private TMP_Text _difficultyNameText;
        [SerializeField] private TMP_Text _difficultyDescText;
        [SerializeField] private Image _difficultyIcon;
        [SerializeField] private Image _backgroundGlow;

        [Header("=== OK BUTONLARI ===")]
        [SerializeField] private Button _leftArrowButton;
        [SerializeField] private Button _rightArrowButton;
        [SerializeField] private Image _leftArrowImage;
        [SerializeField] private Image _rightArrowImage;

        [Header("=== MODIFIYE GÖSTERGELERİ ===")]
        [SerializeField] private TMP_Text _voidSpeedText;
        [SerializeField] private TMP_Text _scoreMultText;
        [SerializeField] private TMP_Text _trapChanceText;
        [SerializeField] private Slider _voidSpeedSlider;
        [SerializeField] private Slider _scoreMultSlider;

        [Header("=== KİLİT OVERLAY ===")]
        [SerializeField] private GameObject _lockedOverlay;
        [SerializeField] private TMP_Text _unlockRequirementText;

        [Header("=== ANİMASYON ===")]
        [SerializeField] private float _transitionDuration = 0.25f;
        [SerializeField] private float _arrowPunchScale = 1.3f;
        [SerializeField] private AnimationCurve _animationCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

        [Header("=== SES ===")]
        [SerializeField] private AudioClip _switchSound;
        [SerializeField] private AudioClip _lockedSound;
        [SerializeField] private AudioClip _confirmSound;

        #endregion

        #region === PRIVATE FIELDS ===

        private DifficultyLevel _displayedLevel;
        private Coroutine _transitionCoroutine;
        private AudioSource _audioSource;
        private bool _isTransitioning;

        // Renk paleti
        private readonly Color COLOR_EASY = new Color(0.2f, 1f, 0.4f);
        private readonly Color COLOR_NORMAL = new Color(1f, 0.84f, 0f);
        private readonly Color COLOR_HARD = new Color(1f, 0.3f, 0.2f);
        private readonly Color COLOR_EXPERT = new Color(0.8f, 0.2f, 1f);
        private readonly Color COLOR_NIGHTMARE = new Color(0.3f, 0.1f, 0.4f);
        private readonly Color COLOR_LOCKED = new Color(0.4f, 0.4f, 0.4f);

        #endregion

        #region === UNITY LIFECYCLE ===

        private void Awake()
        {
            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
                _audioSource.playOnAwake = false;
            }
        }

        private void Start()
        {
            SetupButtons();
            
            if (DifficultyManager.HasInstance)
            {
                _displayedLevel = DifficultyManager.Instance.CurrentLevel;
                UpdateDisplay(false);
            }
        }

        private void OnEnable()
        {
            // Panel açıldığında güncelle
            if (DifficultyManager.HasInstance)
            {
                _displayedLevel = DifficultyManager.Instance.CurrentLevel;
                UpdateDisplay(false);
            }
        }

        private void Update()
        {
            HandleInput();
        }

        private void SetupButtons()
        {
            if (_leftArrowButton != null)
                _leftArrowButton.onClick.AddListener(OnLeftArrowClicked);
            
            if (_rightArrowButton != null)
                _rightArrowButton.onClick.AddListener(OnRightArrowClicked);
        }

        #endregion

        #region === INPUT ===

                private void HandleInput()
        {
            if (_isTransitioning) return;

            // UnityEngine.Input kullan (namespace çakışmasını önle)
            if (UnityEngine.Input.GetKeyDown(KeyCode.LeftArrow) || UnityEngine.Input.GetKeyDown(KeyCode.A))
            {
                OnLeftArrowClicked();
            }
            else if (UnityEngine.Input.GetKeyDown(KeyCode.RightArrow) || UnityEngine.Input.GetKeyDown(KeyCode.D))
            {
                OnRightArrowClicked();
            }
        }

        private void OnLeftArrowClicked()
        {
            if (_isTransitioning) return;

            int currentIndex = (int)_displayedLevel;
            if (currentIndex <= 0)
            {
                // En soldayız, animasyon göster ama değiştirme
                StartCoroutine(ShakeArrow(_leftArrowImage, false));
                return;
            }

            _displayedLevel = (DifficultyLevel)(currentIndex - 1);
            PlaySound(_switchSound);
            StartCoroutine(AnimateArrow(_leftArrowImage));
            UpdateDisplay(true);
        }

        private void OnRightArrowClicked()
        {
            if (_isTransitioning) return;

            int currentIndex = (int)_displayedLevel;
            int maxIndex = DifficultyManager.HasInstance 
                ? DifficultyManager.Instance.TotalDifficultyCount - 1 
                : 4;

            if (currentIndex >= maxIndex)
            {
                // En sağdayız
                StartCoroutine(ShakeArrow(_rightArrowImage, false));
                return;
            }

            DifficultyLevel nextLevel = (DifficultyLevel)(currentIndex + 1);
            
            // Kilit kontrolü
            if (DifficultyManager.HasInstance && !DifficultyManager.Instance.IsDifficultyUnlocked(nextLevel))
            {
                PlaySound(_lockedSound);
                StartCoroutine(ShakeArrow(_rightArrowImage, true));
                ShowLockedMessage(nextLevel);
                return;
            }

            _displayedLevel = nextLevel;
            PlaySound(_switchSound);
            StartCoroutine(AnimateArrow(_rightArrowImage));
            UpdateDisplay(true);
        }

        #endregion

        #region === DISPLAY UPDATE ===

        private void UpdateDisplay(bool animate)
        {
            if (!DifficultyManager.HasInstance) return;

            DifficultySettings settings = DifficultyManager.Instance.GetDifficultyByIndex((int)_displayedLevel);
            if (settings == null) return;

            // Zorluğu ayarla
            DifficultyManager.Instance.SetDifficulty(_displayedLevel);

            if (animate && _transitionCoroutine != null)
            {
                StopCoroutine(_transitionCoroutine);
            }

            if (animate)
            {
                _transitionCoroutine = StartCoroutine(AnimateTransition(settings));
            }
            else
            {
                ApplyDisplayImmediate(settings);
            }

            // Ok butonlarını güncelle
            UpdateArrowStates();

            // Kilit overlay
            bool isLocked = !DifficultyManager.Instance.IsDifficultyUnlocked(_displayedLevel);
            if (_lockedOverlay != null)
                _lockedOverlay.SetActive(isLocked);
        }

        private void ApplyDisplayImmediate(DifficultySettings settings)
        {
            Color diffColor = GetDifficultyColor(_displayedLevel);

            // Ana metin
            if (_difficultyNameText != null)
            {
                _difficultyNameText.text = settings.DisplayName;
                _difficultyNameText.color = diffColor;
            }

            // Açıklama
            if (_difficultyDescText != null)
            {
                _difficultyDescText.text = settings.Description;
            }

            // Arka plan glow
            if (_backgroundGlow != null)
            {
                Color glowColor = diffColor;
                glowColor.a = 0.3f;
                _backgroundGlow.color = glowColor;
            }

            // Modifiye göstergeleri
            UpdateModifierDisplays(settings);
        }

        private IEnumerator AnimateTransition(DifficultySettings settings)
        {
            _isTransitioning = true;

            Color diffColor = GetDifficultyColor(_displayedLevel);
            Color startColor = _difficultyNameText != null ? _difficultyNameText.color : Color.white;

            float elapsed = 0f;
            float halfDuration = _transitionDuration * 0.5f;

            // Fade out
            while (elapsed < halfDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = _animationCurve.Evaluate(elapsed / halfDuration);

                if (_difficultyNameText != null)
                {
                    Color c = _difficultyNameText.color;
                    c.a = 1f - t;
                    _difficultyNameText.color = c;
                    _difficultyNameText.transform.localScale = Vector3.Lerp(Vector3.one, Vector3.one * 0.8f, t);
                }

                yield return null;
            }

            // Değerleri güncelle
            ApplyDisplayImmediate(settings);

            // Fade in
            elapsed = 0f;
            while (elapsed < halfDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = _animationCurve.Evaluate(elapsed / halfDuration);

                if (_difficultyNameText != null)
                {
                    Color c = _difficultyNameText.color;
                    c.a = t;
                    _difficultyNameText.color = c;
                    _difficultyNameText.transform.localScale = Vector3.Lerp(Vector3.one * 1.2f, Vector3.one, t);
                }

                yield return null;
            }

            _isTransitioning = false;
        }

        private void UpdateModifierDisplays(DifficultySettings settings)
        {
            // Void Speed
            if (_voidSpeedText != null)
            {
                _voidSpeedText.text = $"Void Speed: {settings.VoidSpeedMultiplier:F1}x";
            }
            if (_voidSpeedSlider != null)
            {
                _voidSpeedSlider.value = settings.VoidSpeedMultiplier / 3f; // 0-3 range
            }

            // Score Multiplier
            if (_scoreMultText != null)
            {
                _scoreMultText.text = $"Score: {settings.ScoreMultiplier:F1}x";
            }
            if (_scoreMultSlider != null)
            {
                _scoreMultSlider.value = settings.ScoreMultiplier / 5f; // 0-5 range
            }

            // Trap Chance
            if (_trapChanceText != null)
            {
                _trapChanceText.text = $"Danger: {settings.TrapPlanetChance * 100:F0}%";
            }
        }

        private void UpdateArrowStates()
        {
            if (!DifficultyManager.HasInstance) return;

            int currentIndex = (int)_displayedLevel;
            int maxUnlockedIndex = DifficultyManager.Instance.UnlockedDifficultyCount - 1;

            // Sol ok
            if (_leftArrowImage != null)
            {
                _leftArrowImage.color = currentIndex > 0 ? Color.white : COLOR_LOCKED;
            }

            // Sağ ok
            if (_rightArrowImage != null)
            {
                bool canGoRight = currentIndex < DifficultyManager.Instance.TotalDifficultyCount - 1;
                DifficultyLevel nextLevel = (DifficultyLevel)(currentIndex + 1);
                bool nextIsLocked = !DifficultyManager.Instance.IsDifficultyUnlocked(nextLevel);

                if (!canGoRight)
                    _rightArrowImage.color = COLOR_LOCKED;
                else if (nextIsLocked)
                    _rightArrowImage.color = new Color(1f, 0.5f, 0f); // Turuncu - kilitli ama göster
                else
                    _rightArrowImage.color = Color.white;
            }
        }

        private void ShowLockedMessage(DifficultyLevel lockedLevel)
        {
            if (_unlockRequirementText == null) return;

            string requirement = lockedLevel switch
            {
                DifficultyLevel.Expert => $"Win {DifficultyManager.Instance.GetWinCount(DifficultyLevel.Hard)}/5 on Hard to unlock",
                DifficultyLevel.Nightmare => $"Win {DifficultyManager.Instance.GetWinCount(DifficultyLevel.Expert)}/10 on Expert to unlock",
                _ => "Complete previous difficulties to unlock"
            };

            _unlockRequirementText.text = requirement;
        }

        #endregion

        #region === ANIMATION ===

        private IEnumerator AnimateArrow(Image arrow)
        {
            if (arrow == null) yield break;

            Vector3 originalScale = arrow.transform.localScale;
            Vector3 punchScale = originalScale * _arrowPunchScale;

            float elapsed = 0f;
            float duration = 0.15f;

            // Scale up
            while (elapsed < duration * 0.5f)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / (duration * 0.5f);
                arrow.transform.localScale = Vector3.Lerp(originalScale, punchScale, t);
                yield return null;
            }

            // Scale down
            elapsed = 0f;
            while (elapsed < duration * 0.5f)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / (duration * 0.5f);
                arrow.transform.localScale = Vector3.Lerp(punchScale, originalScale, t);
                yield return null;
            }

            arrow.transform.localScale = originalScale;
        }

        private IEnumerator ShakeArrow(Image arrow, bool isLocked)
        {
            if (arrow == null) yield break;

            Vector3 originalPos = arrow.transform.localPosition;
            float elapsed = 0f;
            float duration = 0.3f;
            float shakeAmount = 10f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float shake = Mathf.Sin(elapsed * 50f) * shakeAmount * (1f - elapsed / duration);
                arrow.transform.localPosition = originalPos + new Vector3(shake, 0, 0);
                yield return null;
            }

            arrow.transform.localPosition = originalPos;
        }

        #endregion

        #region === HELPERS ===

        private Color GetDifficultyColor(DifficultyLevel level)
        {
            return level switch
            {
                DifficultyLevel.Easy => COLOR_EASY,
                DifficultyLevel.Normal => COLOR_NORMAL,
                DifficultyLevel.Hard => COLOR_HARD,
                DifficultyLevel.Expert => COLOR_EXPERT,
                DifficultyLevel.Nightmare => COLOR_NIGHTMARE,
                _ => Color.white
            };
        }

        private void PlaySound(AudioClip clip)
        {
            if (clip != null && _audioSource != null)
            {
                _audioSource.PlayOneShot(clip);
            }
        }

        #endregion

        #region === PUBLIC API ===

        /// <summary>
        /// Seçili zorluğu onayla (Play butonuna basıldığında)
        /// </summary>
        public bool ConfirmSelection()
        {
            if (!DifficultyManager.HasInstance) return false;

            if (!DifficultyManager.Instance.IsDifficultyUnlocked(_displayedLevel))
            {
                PlaySound(_lockedSound);
                return false;
            }

            PlaySound(_confirmSound);
            return true;
        }

        /// <summary>
        /// Seçili zorluk seviyesi
        /// </summary>
        public DifficultyLevel GetSelectedDifficulty()
        {
            return _displayedLevel;
        }

        #endregion
    }
}