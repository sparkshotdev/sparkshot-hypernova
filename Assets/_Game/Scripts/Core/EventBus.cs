// ═══════════════════════════════════════════════════════════════════════════
// DOSYA: Assets/_Game/Scripts/Core/EventBus.cs
// PROJE: SparkShot: Hypernova
// VERSİYON: 2.2 (Geriye uyumluluk eklendi)
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;
using System;
using System.Collections.Generic;

namespace SparkShot.Core
{
    // ═══════════════════════════════════════════════════════════════════════
    // ENUM TANIMLARI
    // ═══════════════════════════════════════════════════════════════════════

    #region === ENUMS ===

    /// <summary>
    /// Toplanabilir item türleri
    /// </summary>
    public enum LootType
    {
        StarDust = 0,
        EnergyOrb = 1,
        RareGem = 2,
        HealthPack = 3,
        Shield = 4,
        NebulaShard = 5,
        VoidEssence = 6
    }

    #endregion

    // ═══════════════════════════════════════════════════════════════════════
    // EVENT TEMEL SINIFI
    // ═══════════════════════════════════════════════════════════════════════

    #region === EVENT BASE ===

    public abstract class GameEvent { }

    #endregion

    // ═══════════════════════════════════════════════════════════════════════
    // OYUN DURUMU EVENT'LERİ
    // ═══════════════════════════════════════════════════════════════════════

    #region === GAME STATE EVENTS ===

    public class GameStateChangedEvent : GameEvent
    {
        public GameState PreviousState { get; set; }
        public GameState NewState { get; set; }

        public GameStateChangedEvent() { }

        public GameStateChangedEvent(GameState previous, GameState newState)
        {
            PreviousState = previous;
            NewState = newState;
        }
    }

    #endregion

    // ═══════════════════════════════════════════════════════════════════════
    // SPARK EVENT'LERİ
    // ═══════════════════════════════════════════════════════════════════════

    #region === SPARK EVENTS ===

    public class SparkLaunchedEvent : GameEvent
    {
        public Vector2 Velocity { get; set; }
        public Vector2 Position { get; set; }
        public Vector2 Direction { get; set; }
        public float Power { get; set; }
        public bool WasRicochet { get; set; }

        public SparkLaunchedEvent() { }

        public SparkLaunchedEvent(Vector2 velocity, Vector2 position)
        {
            Velocity = velocity;
            Position = position;
            Direction = velocity.normalized;
            Power = velocity.magnitude;
            WasRicochet = false;
        }
    }

    public class SparkOrbitEnteredEvent : GameEvent
    {
        public Vector2 PlanetPosition { get; set; }
        public float OrbitRadius { get; set; }
        public object Planet { get; set; }

        public SparkOrbitEnteredEvent() { }

        public SparkOrbitEnteredEvent(Vector2 planetPosition, float orbitRadius)
        {
            PlanetPosition = planetPosition;
            OrbitRadius = orbitRadius;
        }
    }

    public class SparkOrbitExitedEvent : GameEvent
    {
        public Vector2 ExitVelocity { get; set; }
        public Vector2 ExitPosition { get; set; }
        public object Planet { get; set; }
        public bool WasPerfect { get; set; }

        public SparkOrbitExitedEvent() { }

        public SparkOrbitExitedEvent(Vector2 exitVelocity, Vector2 exitPosition)
        {
            ExitVelocity = exitVelocity;
            ExitPosition = exitPosition;
            WasPerfect = false;
        }
    }

    public class SparkImpactEvent : GameEvent
    {
        public Vector2 ImpactPosition { get; set; }
        public Vector2 ImpactNormal { get; set; }
        public float ImpactForce { get; set; }
        public int ComboCount { get; set; }
        public bool WasRicochet { get; set; }

        public SparkImpactEvent() { }

        public SparkImpactEvent(Vector2 position, Vector2 normal, float force, int combo = 0, bool ricochet = false)
        {
            ImpactPosition = position;
            ImpactNormal = normal;
            ImpactForce = force;
            ComboCount = combo;
            WasRicochet = ricochet;
        }
    }

    #endregion

    // ═══════════════════════════════════════════════════════════════════════
    // GAMEPLAY EVENT'LERİ
    // ═══════════════════════════════════════════════════════════════════════

    #region === GAMEPLAY EVENTS ===

    public class RicochetTriggeredEvent : GameEvent
    {
        public int ComboCount { get; set; }
        public Vector2 Position { get; set; }
        public float Intensity { get; set; }
        public Vector2 NewDirection { get; set; }

        public RicochetTriggeredEvent() { }

        public RicochetTriggeredEvent(int comboCount, Vector2 position, float intensity = 1f)
        {
            ComboCount = comboCount;
            Position = position;
            Intensity = intensity;
        }
    }

    public class HeightChangedEvent : GameEvent
    {
        public float CurrentHeight { get; set; }
        public float MaxHeight { get; set; }

        public HeightChangedEvent() { }

        public HeightChangedEvent(float currentHeight, float maxHeight)
        {
            CurrentHeight = currentHeight;
            MaxHeight = maxHeight;
        }
    }

    /// <summary>
    /// Loot toplandığında
    /// </summary>
    public class LootCollectedEvent : GameEvent
    {
        public LootType Type { get; set; }
        
        // GERİYE UYUMLULUK: Eski kod "LootType" property kullanıyor olabilir
        public LootType LootType 
        { 
            get => Type; 
            set => Type = value; 
        }
        
        public int Amount { get; set; }
        public Vector2 Position { get; set; }

        public LootCollectedEvent() { }

        public LootCollectedEvent(LootType type, int amount, Vector2 position)
        {
            Type = type;
            Amount = amount;
            Position = position;
        }
    }

    /// <summary>
    /// Oyuncu öldüğünde
    /// </summary>
    public class PlayerDiedEvent : GameEvent
    {
        public Vector2 DeathPosition { get; set; }
        public string DeathReason { get; set; }
        
        // GERİYE UYUMLULUK: Eski kod "Cause" property kullanıyor olabilir
        public string Cause 
        { 
            get => DeathReason; 
            set => DeathReason = value; 
        }
        
        public float FinalHeight { get; set; }

        public PlayerDiedEvent() { }

        public PlayerDiedEvent(Vector2 deathPosition, string deathReason = "Void")
        {
            DeathPosition = deathPosition;
            DeathReason = deathReason;
        }
    }

    #endregion

    // ═══════════════════════════════════════════════════════════════════════
    // JUICE EVENT'LERİ
    // ═══════════════════════════════════════════════════════════════════════

    #region === JUICE EVENTS ===

    public class VoidApproachingEvent : GameEvent
    {
        public float ProximityNormalized { get; set; }

        public VoidApproachingEvent() { }

        public VoidApproachingEvent(float proximity)
        {
            ProximityNormalized = Mathf.Clamp01(proximity);
        }
    }

    public class ScreenShakeEvent : GameEvent
    {
        public float Intensity { get; set; }
        public float Duration { get; set; }

        public ScreenShakeEvent() { }

        public ScreenShakeEvent(float intensity, float duration = 0.15f)
        {
            Intensity = intensity;
            Duration = duration;
        }
    }

    public class HitStopEvent : GameEvent
    {
        public float Duration { get; set; }
        public float TimeScale { get; set; }

        public HitStopEvent() { }

        public HitStopEvent(float duration = 0.05f, float timeScale = 0.1f)
        {
            Duration = duration;
            TimeScale = timeScale;
        }
    }

    public class HyperDashEvent : GameEvent
    {
        public Vector2 Position { get; set; }
        public Vector2 Direction { get; set; }
        public bool IsCharging { get; set; }
        public int ChargesRemaining { get; set; }

        public HyperDashEvent() { }

        public HyperDashEvent(Vector2 position, Vector2 direction, bool isCharging, int charges = 0)
        {
            Position = position;
            Direction = direction;
            IsCharging = isCharging;
            ChargesRemaining = charges;
        }
    }

    public class PerfectLaunchEvent : GameEvent
    {
        public Vector2 Position { get; set; }
        public Vector2 Direction { get; set; }
        public float SpeedMultiplier { get; set; }

        public PerfectLaunchEvent() { }

        public PerfectLaunchEvent(Vector2 position, Vector2 direction, float speedMultiplier = 1.5f)
        {
            Position = position;
            Direction = direction;
            SpeedMultiplier = speedMultiplier;
        }
    }

    public class ComboMilestoneEvent : GameEvent
    {
        public int ComboCount { get; set; }
        public Vector2 Position { get; set; }

        public ComboMilestoneEvent() { }

        public ComboMilestoneEvent(int combo, Vector2 position)
        {
            ComboCount = combo;
            Position = position;
        }
    }

    #endregion

    // ═══════════════════════════════════════════════════════════════════════
    // EVENT BUS CORE
    // ═══════════════════════════════════════════════════════════════════════

    #region === EVENT BUS CORE ===

    public static class EventBus
    {
        private static readonly Dictionary<Type, Delegate> _eventHandlers =
            new Dictionary<Type, Delegate>();

        public static void Subscribe<T>(Action<T> handler) where T : GameEvent
        {
            if (handler == null) return;

            Type eventType = typeof(T);

            if (_eventHandlers.TryGetValue(eventType, out Delegate existingHandler))
            {
                _eventHandlers[eventType] = Delegate.Combine(existingHandler, handler);
            }
            else
            {
                _eventHandlers[eventType] = handler;
            }
        }

        public static void Unsubscribe<T>(Action<T> handler) where T : GameEvent
        {
            if (handler == null) return;

            Type eventType = typeof(T);

            if (_eventHandlers.TryGetValue(eventType, out Delegate existingHandler))
            {
                Delegate newHandler = Delegate.Remove(existingHandler, handler);

                if (newHandler == null)
                    _eventHandlers.Remove(eventType);
                else
                    _eventHandlers[eventType] = newHandler;
            }
        }

        public static void Publish<T>(T eventData) where T : GameEvent
        {
            if (eventData == null) return;

            Type eventType = typeof(T);

            if (_eventHandlers.TryGetValue(eventType, out Delegate existingHandler))
            {
                (existingHandler as Action<T>)?.Invoke(eventData);
            }
        }

        public static void ClearAllSubscriptions()
        {
            _eventHandlers.Clear();
        }
    }

    #endregion
}