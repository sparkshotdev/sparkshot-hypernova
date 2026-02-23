// ═══════════════════════════════════════════════════════════════════════════
// DOSYA: Assets/_Game/Scripts/Systems/ComboManager.cs
// PROJE: SparkShot: Hypernova
// VERSİYON: 1.0 — GDD Bölüm 3.6 Uyumlu
// AÇIKLAMA: Merkezi Combo + Trick Engine.
//           EventBus'tan beslenir, skor ve juice sistemlerini tetikler.
//           "Spaghetti yok" — tek sorumluluk, pure EventBus.
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;
using System.Collections.Generic;
using SparkShot.Core;

namespace SparkShot.Systems
{
    // ───────────────────────────────────────────────────────────────────────
    // TRICK EVENT  (GDD 3.6.1)
    // ───────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Bir trick tetiklendiğinde yayınlanır.
    /// TrickName: "BANKSHOT", "CLOSE CALL", "AIR SNIPE" …
    /// </summary>
    public class TrickTriggeredEvent : GameEvent
    {
        public string TrickName     { get; set; }
        public int    BonusScore    { get; set; }
        public float  ComboMult     { get; set; }
        public Vector2 Position     { get; set; }

        public TrickTriggeredEvent() { }
        public TrickTriggeredEvent(string name, int bonus, float mult, Vector2 pos)
        {
            TrickName  = name;
            BonusScore = bonus;
            ComboMult  = mult;
            Position   = pos;
        }
    }

    /// <summary>
    /// Combo sayacı değiştiğinde yayınlanır.
    /// </summary>
    public class ComboChangedEvent : GameEvent
    {
        public int   Count      { get; set; }
        public float Multiplier { get; set; }
        public bool  IsReset    { get; set; }

        public ComboChangedEvent() { }
        public ComboChangedEvent(int count, float mult, bool isReset = false)
        {
            Count      = count;
            Multiplier = mult;
            IsReset    = isReset;
        }
    }

    // ───────────────────────────────────────────────────────────────────────
    // COMBO MANAGER
    // ───────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Combo penceresi + Trick engine.
    ///
    /// COMBO KURALI:
    ///   → Her orbit girişi +1 combo
    ///   → Her ricochet +1 combo
    ///   → Her bouncer +1 combo
    ///   → comboDuration süresi dolunca sıfırlanır
    ///   → Ölüm anında sıfırlanır
    ///
    /// TRICK KURALI (GDD 3.6.1):
    ///   → BANKSHOT           : 1 wall ricochet
    ///   → DOUBLE RICOCHET    : 2 ardışık wall ricochet
    ///   → TRIPLE RICOCHET!   : 3+ ardışık wall ricochet
    ///   → AIR SNIPE          : Mid-air aim ile orbit girişi
    ///   → CLOSE CALL         : Void near-miss
    ///   → BOUNCE!            : Bouncer tetikleme
    ///   → HEAT DODGE         : Lava'dan hızlı çıkış (< %50 timer)
    ///   → VOID ESCAPE        : VoidPlanet'ten hızlı çıkış
    ///   → LAST SECOND        : Crumbling gezegenden son anda çıkış
    ///   → SLINGSHOT AROUND   : BlackHole yakınında fırlatış
    ///   → PERFECT            : İdeal açı (SparkController tetikler)
    ///   → INTERCEPT          : Moving planet'e isabet
    /// </summary>
    public class ComboManager : Singleton<ComboManager>
    {
        // ── TUNING ──────────────────────────────────────────────────────────

        [Header("=== COMBO PENCERE ===")]
        [Tooltip("Combo sıfırlanmadan önce bekleme süresi (saniye)")]
        [SerializeField] private float _comboDuration = 2.5f;

        [Header("=== ÇARPAN AYARLARI ===")]
        [SerializeField] private float _baseMultiplier      = 1.0f;
        [SerializeField] private float _incrementPerAction  = 0.15f;
        [SerializeField] private float _maxMultiplier       = 5.0f;

        [Header("=== TRICK SKOR TABLOSU ===")]
        // Inspector'dan görülebilir ama koddan doldurulur
        [SerializeField] private TrickScoreEntry[] _trickScores;

        [Header("=== DEBUG ===")]
        [SerializeField] private bool _showLogs = false;

        // ── RUNTIME ────────────────────────────────────────────────────────

        private int   _comboCount;
        private float _comboTimer;
        private float _currentMultiplier;
        private bool  _comboActive;

        // Ardışık wall bounce sayacı (BANKSHOT / DOUBLE / TRIPLE için)
        private int   _consecutiveWallBounces;
        private float _lastWallBounceTime;
        private const float WALL_BOUNCE_WINDOW = 1.2f;

        // Mid-air token durumu (AIR SNIPE tespiti için)
        private bool _midAirTokenActive;

        // Trick skor sözlüğü (runtime)
        private readonly Dictionary<string, int> _trickScoreMap
            = new Dictionary<string, int>();

        // ── PROPERTIES ──────────────────────────────────────────────────────

        public int   ComboCount         => _comboCount;
        public float CurrentMultiplier  => _currentMultiplier;
        public bool  IsComboActive      => _comboActive;
        public int   RunMaxCombo        { get; private set; }

        // ── LIFECYCLE ───────────────────────────────────────────────────────

        protected override void OnSingletonAwake()
        {
            BuildTrickScoreMap();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<SparkOrbitEnteredEvent>  (OnOrbitEntered);
            EventBus.Subscribe<RicochetTriggeredEvent>  (OnRicochet);
            EventBus.Subscribe<PlayerDiedEvent>          (OnDeath);
            EventBus.Subscribe<GameStateChangedEvent>   (OnGameStateChanged);
            // Özel trick tetikleyiciler
            EventBus.Subscribe<VoidApproachingEvent>    (OnVoidApproaching);
            EventBus.Subscribe<BouncerHitEvent>         (OnBouncerHit);
            EventBus.Subscribe<LavaDodgeEvent>          (OnLavaDodge);
            EventBus.Subscribe<VoidPlanetEscapeEvent>   (OnVoidPlanetEscape);
            EventBus.Subscribe<CrumblingEscapeEvent>    (OnCrumblingEscape);
            EventBus.Subscribe<BlackHoleNearMissEvent>  (OnBlackHoleNearMiss);
            EventBus.Subscribe<MovingPlanetHitEvent>    (OnMovingPlanetHit);
            EventBus.Subscribe<MidAirTokenGrantedEvent> (OnMidAirTokenGranted);
            EventBus.Subscribe<MidAirTokenUsedEvent>    (OnMidAirTokenUsed);
            EventBus.Subscribe<PerfectLaunchEvent>      (OnPerfectLaunch);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<SparkOrbitEnteredEvent>  (OnOrbitEntered);
            EventBus.Unsubscribe<RicochetTriggeredEvent>  (OnRicochet);
            EventBus.Unsubscribe<PlayerDiedEvent>          (OnDeath);
            EventBus.Unsubscribe<GameStateChangedEvent>   (OnGameStateChanged);
            EventBus.Unsubscribe<VoidApproachingEvent>    (OnVoidApproaching);
            EventBus.Unsubscribe<BouncerHitEvent>         (OnBouncerHit);
            EventBus.Unsubscribe<LavaDodgeEvent>          (OnLavaDodge);
            EventBus.Unsubscribe<VoidPlanetEscapeEvent>   (OnVoidPlanetEscape);
            EventBus.Unsubscribe<CrumblingEscapeEvent>    (OnCrumblingEscape);
            EventBus.Unsubscribe<BlackHoleNearMissEvent>  (OnBlackHoleNearMiss);
            EventBus.Unsubscribe<MovingPlanetHitEvent>    (OnMovingPlanetHit);
            EventBus.Unsubscribe<MidAirTokenGrantedEvent> (OnMidAirTokenGranted);
            EventBus.Unsubscribe<MidAirTokenUsedEvent>    (OnMidAirTokenUsed);
            EventBus.Unsubscribe<PerfectLaunchEvent>      (OnPerfectLaunch);
        }

        private void Update()
        {
            if (!_comboActive) return;

            _comboTimer -= Time.deltaTime;
            if (_comboTimer <= 0f)
                ResetCombo();
        }

        // ── COMBO CORE ──────────────────────────────────────────────────────

        private void IncrementCombo()
        {
            _comboCount++;
            _comboTimer = _comboDuration;
            _comboActive = true;

            _currentMultiplier = Mathf.Min(
                _baseMultiplier + (_comboCount * _incrementPerAction),
                _maxMultiplier
            );

            if (_comboCount > RunMaxCombo) RunMaxCombo = _comboCount;

            EventBus.Publish(new ComboChangedEvent(_comboCount, _currentMultiplier));

            // Milestone check (GDD — ComboMilestoneEvent)
            if (_comboCount is 5 or 10 or 25 or 50)
                EventBus.Publish(new ComboMilestoneEvent(_comboCount, Vector2.zero));

            Log($"Combo: {_comboCount} x{_currentMultiplier:F1}");
        }

        private void ResetCombo()
        {
            if (_comboCount > 0)
                EventBus.Publish(new ComboChangedEvent(0, _baseMultiplier, isReset: true));

            _comboCount        = 0;
            _currentMultiplier = _baseMultiplier;
            _comboActive       = false;
            _comboTimer        = 0f;
        }

        // ── TRICK CORE ──────────────────────────────────────────────────────

        /// <summary>
        /// Herhangi bir trick tetikle.
        /// Skor = BaseTrickScore * CurrentMultiplier
        /// </summary>
        public void TriggerTrick(string trickName, Vector2 worldPosition)
        {
            int baseScore = _trickScoreMap.TryGetValue(trickName, out int s) ? s : 0;
            int finalScore = Mathf.RoundToInt(baseScore * _currentMultiplier);

            EventBus.Publish(new TrickTriggeredEvent(
                trickName, finalScore, _currentMultiplier, worldPosition
            ));

            // Trick, combo'yu da ilerletir
            IncrementCombo();

            Log($"TRICK: {trickName} → +{finalScore}");
        }

        // ── EVENT HANDLERS ──────────────────────────────────────────────────

        // — Orbit girişi → combo +1
        private void OnOrbitEntered(SparkOrbitEnteredEvent e)
        {
            // Mid-air token kullanılmışsa → AIR SNIPE trick
            if (_midAirTokenActive)
            {
                _midAirTokenActive = false;
                TriggerTrick("AIR SNIPE", e.PlanetPosition);
                return;
            }
            IncrementCombo();
        }

        // — Wall ricochet → BANKSHOT / DOUBLE / TRIPLE
        private void OnRicochet(RicochetTriggeredEvent e)
        {
            float now = Time.time;

            if (now - _lastWallBounceTime < WALL_BOUNCE_WINDOW)
                _consecutiveWallBounces++;
            else
                _consecutiveWallBounces = 1;

            _lastWallBounceTime = now;

            string trickName = _consecutiveWallBounces switch
            {
                1 => "BANKSHOT",
                2 => "DOUBLE RICOCHET",
                _ => "TRIPLE RICOCHET!"
            };

            TriggerTrick(trickName, e.Position);
        }

        private void OnBouncerHit(BouncerHitEvent e)
        {
            TriggerTrick("BOUNCE!", e.Position);
        }

        private void OnVoidApproaching(VoidApproachingEvent e)
        {
            // Sadece çok yakın mesafede → CLOSE CALL
            if (e.ProximityNormalized >= 0.95f)
                TriggerTrick("CLOSE CALL", Vector2.zero);
        }

        private void OnLavaDodge(LavaDodgeEvent e)
        {
            TriggerTrick("HEAT DODGE", e.Position);
        }

        private void OnVoidPlanetEscape(VoidPlanetEscapeEvent e)
        {
            TriggerTrick("VOID ESCAPE", e.Position);
        }

        private void OnCrumblingEscape(CrumblingEscapeEvent e)
        {
            TriggerTrick("LAST SECOND", e.Position);
        }

        private void OnBlackHoleNearMiss(BlackHoleNearMissEvent e)
        {
            TriggerTrick("SLINGSHOT AROUND", e.Position);
        }

        private void OnMovingPlanetHit(MovingPlanetHitEvent e)
        {
            TriggerTrick("INTERCEPT", e.Position);
        }

        private void OnMidAirTokenGranted(MidAirTokenGrantedEvent _)
        {
            // Token hazır — bir sonraki orbit girişi AIR SNIPE olabilir
            _midAirTokenActive = true;
        }

        private void OnMidAirTokenUsed(MidAirTokenUsedEvent _)
        {
            // Token tüketildi (aim ile değil, başka bir şekilde)
            _midAirTokenActive = false;
        }

        private void OnPerfectLaunch(PerfectLaunchEvent e)
        {
            TriggerTrick("PERFECT", e.Position);
        }

        private void OnDeath(PlayerDiedEvent _)
        {
            _consecutiveWallBounces = 0;
            _midAirTokenActive      = false;
            ResetCombo();
        }

        private void OnGameStateChanged(GameStateChangedEvent e)
        {
            if (e.NewState == GameState.Playing &&
               (e.PreviousState == GameState.GameOver ||
                e.PreviousState == GameState.MainMenu))
            {
                RunMaxCombo = 0;
                _consecutiveWallBounces = 0;
                _midAirTokenActive = false;
                ResetCombo();
            }
        }

        // ── SETUP ───────────────────────────────────────────────────────────

        private void BuildTrickScoreMap()
        {
            // GDD Bölüm 3.6.1 skor tablosu
            _trickScoreMap.Clear();
            _trickScoreMap["PERFECT"]           = 50;
            _trickScoreMap["BANKSHOT"]          = 30;
            _trickScoreMap["DOUBLE RICOCHET"]   = 75;
            _trickScoreMap["TRIPLE RICOCHET!"]  = 150;
            _trickScoreMap["AIR SNIPE"]         = 100;
            _trickScoreMap["CLOSE CALL"]        = 40;
            _trickScoreMap["BOUNCE!"]           = 25;
            _trickScoreMap["HEAT DODGE"]        = 60;
            _trickScoreMap["VOID ESCAPE"]       = 60;
            _trickScoreMap["INTERCEPT"]         = 45;
            _trickScoreMap["LAST SECOND"]       = 80;
            _trickScoreMap["SLINGSHOT AROUND"]  = 120;

            // Inspector görünümü için diziyi doldur
            _trickScores = new TrickScoreEntry[_trickScoreMap.Count];
            int i = 0;
            foreach (var kv in _trickScoreMap)
            {
                _trickScores[i++] = new TrickScoreEntry
                    { trickName = kv.Key, baseScore = kv.Value };
            }
        }

        // ── DEBUG ────────────────────────────────────────────────────────────

        private void Log(string msg)
        {
            if (_showLogs) Debug.Log($"[ComboManager] {msg}");
        }

        // ── HELPER ──────────────────────────────────────────────────────────

        [System.Serializable]
        public struct TrickScoreEntry
        {
            public string trickName;
            public int    baseScore;
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // COMBO / TRICK SİSTEMİ EVENTS
    // Tüm event'ler burada — başka dosya açmak yerine
    // ═══════════════════════════════════════════════════════════════════════

    // — Bouncer gezegene çarptığında
    public class BouncerHitEvent : GameEvent
    {
        public Vector2 Position { get; set; }
        public BouncerHitEvent() { }
        public BouncerHitEvent(Vector2 pos) { Position = pos; }
    }

    // — Lava'dan hızlı çıkış (< %50 timer)
    public class LavaDodgeEvent : GameEvent
    {
        public Vector2 Position    { get; set; }
        public float   TimerRatio  { get; set; }   // 0-1: ne kadar erken çıkıldı
        public LavaDodgeEvent() { }
        public LavaDodgeEvent(Vector2 pos, float ratio) { Position = pos; TimerRatio = ratio; }
    }

    // — VoidPlanet'ten hızlı çıkış
    public class VoidPlanetEscapeEvent : GameEvent
    {
        public Vector2 Position { get; set; }
        public VoidPlanetEscapeEvent() { }
        public VoidPlanetEscapeEvent(Vector2 pos) { Position = pos; }
    }

    // — Crumbling'den son anda çıkış
    public class CrumblingEscapeEvent : GameEvent
    {
        public Vector2 Position   { get; set; }
        public float   TimeLeft   { get; set; }   // kaç saniye kalmıştı
        public CrumblingEscapeEvent() { }
        public CrumblingEscapeEvent(Vector2 pos, float tLeft) { Position = pos; TimeLeft = tLeft; }
    }

    // — BlackHole yakınından geçiş
    public class BlackHoleNearMissEvent : GameEvent
    {
        public Vector2 Position { get; set; }
        public BlackHoleNearMissEvent() { }
        public BlackHoleNearMissEvent(Vector2 pos) { Position = pos; }
    }

    // — Moving planet'e isabet
    public class MovingPlanetHitEvent : GameEvent
    {
        public Vector2 Position { get; set; }
        public MovingPlanetHitEvent() { }
        public MovingPlanetHitEvent(Vector2 pos) { Position = pos; }
    }

    // — Mid-Air Token verildi (Bouncer'dan)
    public class MidAirTokenGrantedEvent : GameEvent { }

    // — Mid-Air Token tüketildi
    public class MidAirTokenUsedEvent : GameEvent { }
}
