namespace DoNumberi.Phone.Apps
{
    public class StaticInfoPhoneApp : IPhoneApp
    {
        private readonly string _body;

        public StaticInfoPhoneApp(PhoneAppId appId, string body)
        {
            AppId = appId;
            _body = body;
        }

        public PhoneAppId AppId { get; }
        public string FooterHint => "RMB / BACKSPACE Back";

        public void OnOpen() { }
        public void OnNavigate(PhoneNavDirection dir) { }
        public void OnConfirm() { }
        public string BuildBodyText() => _body;
    }
}
