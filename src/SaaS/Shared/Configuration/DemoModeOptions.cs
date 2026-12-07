namespace SaaS.Shared.Configuration;

public sealed class DemoModeOptions
{
    public const string EnabledKey = "SAAS_DEMO_MODE";
    public const string PasswordKey = "SAAS_DEMO_PASSWORD";
    public const string LocalAutofillKey = "SAAS_LOCAL_DEMO_AUTOFILL";

    public bool Enabled { get; set; }
    public bool LocalAutofillEnabled { get; set; }
    public string Password { get; set; } = string.Empty;

    public static bool HasValidPassword(string? password) =>
        password is { Length: >= 12 } &&
        password.Any(char.IsUpper) &&
        password.Any(char.IsLower) &&
        password.Any(char.IsDigit) &&
        password.Any(character => !char.IsLetterOrDigit(character)) &&
        password.Distinct().Take(4).Count() == 4;
}
