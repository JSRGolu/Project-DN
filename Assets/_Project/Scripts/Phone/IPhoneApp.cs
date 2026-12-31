namespace DoNumberi.Phone
{
    public enum PhoneNavDirection
    {
        Up,
        Down,
        Left,
        Right
    }

    /// <summary>
    /// Contract for every modular JugaadOS phone app.
    /// Adding a new app never requires modifying PhoneController's input/render logic.
    /// </summary>
    public interface IPhoneApp
    {
        PhoneAppId AppId { get; }
        string FooterHint { get; }
        void OnOpen();
        void OnNavigate(PhoneNavDirection dir);
        void OnConfirm();
        string BuildBodyText();
    }
}
