namespace DoNumberi.Phone.Apps
{
    public class SettingsPhoneApp : IPhoneApp
    {
        private readonly PhoneController _phone;

        public SettingsPhoneApp(PhoneController phone)
        {
            _phone = phone;
        }

        public PhoneAppId AppId => PhoneAppId.Settings;
        public string FooterHint => "ENTER/LMB Toggle  •  RMB/BKSP Back";

        public void OnOpen() { }
        public void OnNavigate(PhoneNavDirection dir) { }

        public void OnConfirm()
        {
            if (_phone != null) _phone.ToggleRingtoneMute();
        }

        public string BuildBodyText()
        {
            bool muted = _phone != null && _phone.RingtoneMuted;
            bool dark = _phone == null || _phone.DarkWallpaper;
            return
                $"JUGAADOS v2.1\n\n" +
                $"• Ringtone: {(muted ? "MUTED" : "ON")}\n" +
                $"• Wallpaper: {(dark ? "Midnight Slate" : "Warm Paper")}\n\n" +
                $"Press [Enter / LMB] to toggle Ringtone.";
        }
    }
}
