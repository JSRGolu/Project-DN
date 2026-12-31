using System;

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
    /// Decoupled event hub connecting Managers, HUD, Jugaad Phone, and world actors.
    /// Always unsubscribe in OnDisable/OnDestroy to prevent ghost references on scene reload.
    /// </summary>
    public static class GameEvents
    {
        // Progression & Contacts
        public static event Action<int, int, int> OnXPChanged;
        public static event Action<string> OnContactUnlocked;

        // Economy & Inventory
        public static event Action<long, long> OnMoneyChanged;
        public static event Action OnInventoryUpdated;

        // Law, Image & World
        public static event Action<int, float> OnGarmiChanged;
        public static event Action<int> OnIzzatChanged;
        public static event Action<int, string> OnCalendarEventStarted;
        public static event Action<string> OnChintuTrigger;

        // Global 1-second simulation pulse
        public static event Action<float> OnWorldSecondTick;

        public static void RaiseXP(int xp, int rank, int sub) => OnXPChanged?.Invoke(xp, rank, sub);
        public static void RaiseContactUnlocked(string id) => OnContactUnlocked?.Invoke(id);
        public static void RaiseMoney(long kaala, long safed) => OnMoneyChanged?.Invoke(kaala, safed);
        public static void RaiseInventoryUpdated() => OnInventoryUpdated?.Invoke();
        public static void RaiseGarmi(int lvl, float prog) => OnGarmiChanged?.Invoke(lvl, prog);
        public static void RaiseIzzat(int izzat) => OnIzzatChanged?.Invoke(izzat);
        public static void RaiseCalendarEvent(int day, string id) => OnCalendarEventStarted?.Invoke(day, id);
        public static void RaiseChintu(string stateId) => OnChintuTrigger?.Invoke(stateId);
        public static void RaiseWorldTick(float dt) => OnWorldSecondTick?.Invoke(dt);
    }
}
