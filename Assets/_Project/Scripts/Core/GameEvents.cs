using System;
using UnityEngine;

namespace DoNumberi.Core
{
    public enum NCRZoneId
    {
        JamnaPaar,
        PuraniMandiGaffar,
        Cybergarh,
        SouthEnclave,
        ICDDryPortBorder
    }

    /// <summary>
    /// Decoupled event hub connecting Managers, HUD, Jugaad Phone, Audio/VFX, and world actors.
    /// Always unsubscribe in OnDisable/OnDestroy to prevent ghost references on scene reload.
    /// </summary>
    public static class GameEvents
    {
        // Progression & Contacts
        public static event Action<int, int, int> OnXPChanged;
        public static event Action<string> OnContactUnlocked;

        // Economy & Inventory
        public static event Action<long, long> OnMoneyChanged;
        public static event Action<long> OnNakliChanged;
        public static event Action<long> OnCashEarned;
        public static event Action OnInventoryUpdated;

        // Law, Image & World
        public static event Action<int, float> OnGarmiChanged;
        public static event Action<int> OnIzzatChanged;
        public static event Action<int, string> OnCalendarEventStarted;
        public static event Action<string> OnChintuTrigger;

        // Audio / VFX Hooks (zero gameplay coupling!)
        public static event Action OnPlayerJump;
        public static event Action<string> OnWeaponSwing;
        public static event Action<Vector3, bool> OnMeleeImpact; // hitPoint, hitTarget
        public static event Action<Vector3> OnVehicleHorn;

        // Global 1-second simulation pulse
        public static event Action<float> OnWorldSecondTick;

        public static void RaiseXP(int xp, int rank, int sub) => OnXPChanged?.Invoke(xp, rank, sub);
        public static void RaiseContactUnlocked(string id) => OnContactUnlocked?.Invoke(id);
        public static void RaiseMoney(long kaala, long safed) => OnMoneyChanged?.Invoke(kaala, safed);
        public static void RaiseNakli(long nakliFace) => OnNakliChanged?.Invoke(nakliFace);
        public static void RaiseCashEarned(long amount) => OnCashEarned?.Invoke(amount);
        public static void RaiseInventoryUpdated() => OnInventoryUpdated?.Invoke();
        public static void RaiseGarmi(int lvl, float prog) => OnGarmiChanged?.Invoke(lvl, prog);
        public static void RaiseIzzat(int izzat) => OnIzzatChanged?.Invoke(izzat);
        public static void RaiseCalendarEvent(int day, string id) => OnCalendarEventStarted?.Invoke(day, id);
        public static void RaiseChintu(string stateId) => OnChintuTrigger?.Invoke(stateId);
        public static void RaisePlayerJump() => OnPlayerJump?.Invoke();
        public static void RaiseWeaponSwing(string weaponName) => OnWeaponSwing?.Invoke(weaponName);
        public static void RaiseMeleeImpact(Vector3 point, bool hitLivingOrDummy) => OnMeleeImpact?.Invoke(point, hitLivingOrDummy);
        public static void RaiseVehicleHorn(Vector3 origin) => OnVehicleHorn?.Invoke(origin);
        public static void RaiseWorldTick(float dt) => OnWorldSecondTick?.Invoke(dt);

        /// <summary>
        /// Clears all static subscribers (call on full game reset / domain-reload-disabled runs).
        /// </summary>
        public static void ClearAllSubscribers()
        {
            OnXPChanged = null;
            OnContactUnlocked = null;
            OnMoneyChanged = null;
            OnNakliChanged = null;
            OnCashEarned = null;
            OnInventoryUpdated = null;
            OnGarmiChanged = null;
            OnIzzatChanged = null;
            OnCalendarEventStarted = null;
            OnChintuTrigger = null;
            OnPlayerJump = null;
            OnWeaponSwing = null;
            OnMeleeImpact = null;
            OnVehicleHorn = null;
            OnWorldSecondTick = null;
        }
    }
}
