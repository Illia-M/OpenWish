using System.Globalization;
using System.Resources;
using OpenWish.Shared.Models;

namespace OpenWish.Shared.Localization;

public sealed record UiLanguage(string Tag, string Culture, string NativeName);

public static class UiText
{
    public const string EnglishCulture = "en-US";
    public const string UkrainianCulture = "uk-UA";

    public static IReadOnlyList<UiLanguage> Languages { get; } =
    [
        new("en", EnglishCulture, "English"),
        new("uk", UkrainianCulture, "Українська")
    ];

    private static readonly ResourceManager _resources = new("OpenWish.Shared.Localization.Strings", typeof(UiText).Assembly);
    private static readonly NumberFormatInfo _englishDollars = CultureInfo.GetCultureInfo(EnglishCulture).NumberFormat;
    private static readonly NumberFormatInfo _ukrainianDollars = NumberFormatInfo.ReadOnly(new NumberFormatInfo
    {
        CurrencySymbol = "$",
        CurrencyDecimalSeparator = ",",
        CurrencyGroupSeparator = "\u00a0",
        CurrencyPositivePattern = 3,
        CurrencyNegativePattern = 8
    });

    public static string Language => FindLanguage(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName)?.Tag ?? "en";

    public static string? ResolveCulture(string? language)
    {
        var separator = language?.IndexOf('-') ?? -1;
        var primaryLanguage = separator < 0 ? language : language![..separator];
        return FindLanguage(primaryLanguage)?.Culture;
    }

    private static UiLanguage? FindLanguage(string? tag) =>
        Languages.FirstOrDefault(language => string.Equals(language.Tag, tag, StringComparison.OrdinalIgnoreCase));

    public static string? Find(string key) => _resources.GetString(key, CultureInfo.CurrentUICulture);

    public static string Get(string key) => Find(key) ?? key;

    public static string Get(string key, params object?[] arguments) =>
        string.Format(CultureInfo.CurrentCulture, Get(key), arguments);

    public static string? FindEnglish(string key) => _resources.GetString(key, CultureInfo.InvariantCulture);

    public static string EventParticipantRole(string role) => Find($"Event.Role.{role}") ?? role;

    public static string EventParticipantStatus(string status) => Find($"Event.Status.{status}") ?? status;

    public static string Money(decimal amount) => Money(amount, includeCents: true);

    public static string Money(decimal amount, bool includeCents) =>
        amount.ToString(includeCents ? "C" : "C0", Language == "uk" ? _ukrainianDollars : _englishDollars);

    public static string? Money(decimal? amount) => amount.HasValue ? Money(amount.Value) : null;

    public static string Money(decimal amount, string? currency, bool includeCents = true)
    {
        var code = Currencies.Stored(currency);
        if (code == Currencies.Legacy)
        {
            return Money(amount, includeCents);
        }

        var culture = CultureInfo.GetCultureInfo(Language == "uk" ? UkrainianCulture : EnglishCulture);
        var digits = includeCents ? Currencies.Digits(code) : 0;
        return $"{amount.ToString($"N{digits}", culture)} {code}";
    }

    public static string? Money(decimal? amount, string? currency) =>
        amount.HasValue ? Money(amount.Value, currency) : null;

    public static string MoneyTotals(IReadOnlyList<CurrencyTotal> totals, string? emptyCurrency) =>
        totals.Count == 0 ? Money(0m, emptyCurrency) : string.Join(" · ", totals.Select(total => Money(total.Amount, total.Currency)));

    public static string Plural(string key, int count)
    {
        var absoluteCount = Math.Abs((long)count);
        var lastDigit = absoluteCount % 10;
        var lastTwoDigits = absoluteCount % 100;
        var form = Language == "uk"
            ? UkrainianPluralForm(lastDigit, lastTwoDigits)
            : count == 1 ? "One" : "Other";

        return Get($"{key}.{form}", count);
    }

    private static string UkrainianPluralForm(long lastDigit, long lastTwoDigits) =>
        lastTwoDigits is >= 11 and <= 14 ? "Many" : lastDigit switch
        {
            1 => "One",
            >= 2 and <= 4 => "Few",
            _ => "Many"
        };
}