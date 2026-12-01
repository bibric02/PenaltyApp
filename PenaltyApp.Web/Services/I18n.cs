namespace PenaltyApp.Services;

/// <summary>
/// Мова інтерфейсу: uk (за замовчуванням), ru, en. Тексти пишуться прямо на місці: L.T("укр", "рус", "eng").
/// Документ для PDF/Word завжди українською — це офіційний документ.
/// </summary>
public static class L
{
    public const string StorageKey = "penalty-lang";
    public static readonly (string Code, string Name)[] Languages = [("uk", "Українська"), ("ru", "Русский"), ("en", "English")];

    public static string Lang { get; set; } = "uk";

    public static string Normalize(string? code) => Languages.Any(l => l.Code == code) ? code! : "uk";

    public static string T(string uk, string ru, string en) => Lang switch { "ru" => ru, "en" => en, _ => uk };

    /// <summary>Одиниці зберігаються українською (так вони йдуть у документ), показуються мовою інтерфейсу.</summary>
    public static string Unit(string u) => Lang == "en"
        ? u switch
        {
            "кг" => "kg", "т" => "t", "г" => "g", "л" => "L", "м³" => "m³", "шт" => "pcs", "уп." => "pack",
            "компл." => "set", "м" => "m", "м²" => "m²", "пог. м" => "lin. m", _ => u
        }
        : u;

    public static string Uah => T("грн", "грн", "UAH");
}
