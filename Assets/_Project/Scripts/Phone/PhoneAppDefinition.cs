using System;
using UnityEngine;

namespace DoNumberi.Phone
{
    public enum PhoneAppId
    {
        ChatKaro,
        SamparkJaal,
        DesiPay,
        Naksha,
        RecipeDiary,
        Register,
        DilliNews,
        Chalo,
        Settings
    }

    [Serializable]
    public class PhoneAppDefinition
    {
        public PhoneAppId id;
        public string title;
        public string glyph;
        public Color accentColor = new Color(0.22f, 0.74f, 0.97f);
        public int badgeCount;
        [TextArea(2, 6)] public string placeholderBody;
    }
}
