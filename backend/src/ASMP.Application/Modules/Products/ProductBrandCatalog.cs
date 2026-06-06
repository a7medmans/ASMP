namespace ASMP.Application.Modules.Products;

public static class ProductBrandCatalog
{
    /// <summary>الاسم إنجليزي — الاسم العربي حروف عربية فقط (أو null).</summary>
    public static readonly (string Name, string? NameAr, int Sort)[] Items =
    [
        ("Toyota", "\u062A\u0648\u064A\u0648\u062A\u0627", 1),
        ("Lexus", "\u0644\u0643\u0632\u0633", 2),
        ("Nissan", "\u0646\u064A\u0633\u0627\u0646", 3),
        ("Infiniti", null, 4),
        ("Hyundai", "\u0647\u064A\u0648\u0646\u062F\u0627\u064A", 5),
        ("Kia", "\u0643\u064A\u0627", 6),
        ("Genesis", null, 7),
        ("GMC", "\u062C\u064A \u0627\u0645 \u0633\u064A", 10),
        ("Chevrolet", "\u0634\u064A\u0641\u0631\u0648\u0644\u064A\u0647", 11),
        ("Cadillac", null, 12),
        ("Ford", "\u0641\u0648\u0631\u062F", 13),
        ("Lincoln", null, 14),
        ("Honda", "\u0647\u0648\u0646\u062F\u0627", 20),
        ("Acura", null, 21),
        ("Mazda", "\u0645\u0627\u0632\u062F\u0627", 22),
        ("Mitsubishi", null, 23),
        ("Suzuki", null, 24),
        ("Isuzu", null, 25),
        ("BMW", null, 30),
        ("Mercedes-Benz", "\u0645\u0631\u0633\u064A\u062F\u064A\u0633", 31),
        ("Audi", "\u0623\u0648\u062F\u064A", 32),
        ("Volkswagen", null, 33),
        ("Porsche", "\u0628\u0648\u0631\u0634", 34),
        ("Skoda", null, 35),
        ("Mini", null, 36),
        ("Land Rover", null, 40),
        ("Jaguar", null, 41),
        ("Volvo", null, 42),
        ("Peugeot", null, 43),
        ("Citroën", null, 44),
        ("Renault", null, 45),
        ("Dacia", null, 46),
        ("Jeep", "\u062C\u064A\u0628", 50),
        ("Dodge", null, 51),
        ("Ram", "\u0631\u0627\u0645", 52),
        ("Chrysler", null, 53),
        ("Tesla", null, 54),
        ("Subaru", null, 55),
        ("BYD", null, 60),
        ("Geely", null, 61),
        ("MG", "\u0627\u0645 \u062C\u064A", 62),
        ("Changan", null, 63),
        ("Haval", null, 64),
        ("Great Wall", null, 65),
        ("Chery", null, 66),
        ("JAC", null, 67),
        ("Castrol", null, 100),
        ("Mobil", null, 101),
        ("Shell", "\u0634\u0644", 102),
        ("Total", null, 103),
        ("Motul", null, 104),
        ("Liqui Moly", null, 105),
        ("Petromin", null, 106),
        ("Valvoline", null, 107),
        ("Bosch", "\u0628\u0648\u0634", 110),
        ("Denso", null, 111),
        ("NGK", null, 112),
        ("Brembo", null, 113),
        ("Gates", null, 114),
        ("Mann", null, 115),
        ("Mahle", null, 116),
        ("Valeo", null, 117),
        ("Hella", null, 118),
        ("Febi", null, 119),
        ("ACDelco", null, 120),
        ("Motorcraft", null, 121),
        ("KYB", null, 122),
        ("Monroe", null, 123),
        ("Timken", null, 124),
        ("SKF", null, 125),
        ("Michelin", null, 130),
        ("Bridgestone", null, 131),
        ("Goodyear", null, 132),
        ("Pirelli", null, 133),
        ("Continental", null, 134),
        ("Hankook", null, 135),
        ("Kumho", null, 136),
        ("Yokohama", null, 137),
        ("Dunlop", null, 138),
        ("3M", null, 140),
        ("WIX", null, 141),
        ("K&N", null, 142),
        ("Varta", null, 143),
    ];

    public static bool IsPureArabic(string? text) =>
        !string.IsNullOrWhiteSpace(text) &&
        text.Any(c => c is >= '\u0600' and <= '\u06FF') &&
        !text.Any(c => c is >= 'A' and <= 'Z' or >= 'a' and <= 'z');

    public static bool IsPureLatin(string? text) =>
        !string.IsNullOrWhiteSpace(text) &&
        text.All(c => char.IsLetterOrDigit(c) || char.IsWhiteSpace(c) || c is '&' or '-' or '.' or '\'') &&
        !text.Any(c => c is >= '\u0600' and <= '\u06FF');

    public static string? SanitizeNameAr(string? nameAr) =>
        IsPureArabic(nameAr) ? nameAr : null;
}
