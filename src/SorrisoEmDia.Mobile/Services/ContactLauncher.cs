namespace SorrisoEmDia.Mobile.Services;

/// <summary>
/// Opens the phone's own apps with everything filled in. The user always presses send:
/// the app has no SMS permission and sends nothing by itself.
/// </summary>
public sealed class ContactLauncher(IPhoneDialer dialer, ISms sms, IEmail email, ILauncher launcher)
{
    // Portuguese numbers without a country code. WhatsApp needs the full international number.
    private const string DefaultCountryCode = "351";

    public bool CanCall => dialer.IsSupported;

    public bool CanSendSms => sms.IsComposeSupported;

    public bool CanSendEmail => email.IsComposeSupported;

    public void Call(string phone) => dialer.Open(phone);

    public Task SendSmsAsync(string phone, string text) => sms.ComposeAsync(new SmsMessage(text, phone));

    public Task SendEmailAsync(string to, string subject, string body) => email.ComposeAsync(new EmailMessage(subject, body, to));

    /// <summary>Goes straight to the WhatsApp app, never through a web page.</summary>
    /// <returns>False when WhatsApp is not installed.</returns>
    public Task<bool> SendWhatsAppAsync(string phone, string text) =>
        launcher.TryOpenAsync(new Uri($"whatsapp://send?phone={InternationalDigits(phone)}&text={Uri.EscapeDataString(text)}"));

    internal static string InternationalDigits(string phone)
    {
        var digits = new string([.. phone.Where(char.IsAsciiDigit)]);
        if (digits.StartsWith("00", StringComparison.Ordinal)) return digits[2..];
        return phone.TrimStart().StartsWith('+') || digits.Length != 9 ? digits : DefaultCountryCode + digits;
    }
}
