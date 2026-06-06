using ASMP.Application.Modules.Vehicles.Dtos;
using ASMP.Domain.Workshop;

namespace ASMP.Application.Modules.Vehicles.Services;

internal static class VehicleWorkLineClassifier
{
    private sealed record LineInput(
        ServiceOrderLineType LineType,
        string? ServiceCode,
        string? ProductCategoryCode,
        string Description,
        string? ProductName);

    public static VehicleWorkLineCategory ClassifyInvoiceLine(
        long? productId,
        string? productCategoryCode,
        string description,
        string? productName) =>
        Classify(
            productId.HasValue ? ServiceOrderLineType.Part : ServiceOrderLineType.Labor,
            null,
            productCategoryCode,
            description,
            productName);

    public static VehicleWorkLineCategory Classify(
        ServiceOrderLineType lineType,
        string? serviceCode,
        string? productCategoryCode,
        string description,
        string? productName) =>
        Classify(new LineInput(lineType, serviceCode, productCategoryCode, description, productName));

    public static string Label(VehicleWorkLineCategory category) => category switch
    {
        VehicleWorkLineCategory.Oil => "زيت",
        VehicleWorkLineCategory.Filters => "فلاتر",
        VehicleWorkLineCategory.Tires => "كفرات",
        VehicleWorkLineCategory.Brakes => "فرامل",
        VehicleWorkLineCategory.AC => "مكيف",
        VehicleWorkLineCategory.Battery => "بطارية",
        VehicleWorkLineCategory.Electrical => "كهرباء",
        VehicleWorkLineCategory.Engine => "محرك",
        VehicleWorkLineCategory.Transmission => "ناقل حركة",
        VehicleWorkLineCategory.Suspension => "تعليق",
        VehicleWorkLineCategory.Cooling => "تبريد",
        VehicleWorkLineCategory.Fluids => "سوائل",
        VehicleWorkLineCategory.Diagnostic => "تشخيص",
        VehicleWorkLineCategory.Body => "هيكل",
        VehicleWorkLineCategory.Labor => "أجور",
        VehicleWorkLineCategory.Parts => "قطع غيار",
        _ => "عام",
    };

    private static VehicleWorkLineCategory Classify(LineInput line)
    {
        if (line.LineType == ServiceOrderLineType.Labor && string.IsNullOrWhiteSpace(line.ServiceCode))
            return VehicleWorkLineCategory.Labor;

        var code = Normalize(line.ServiceCode);
        if (code is not null)
        {
            if (code.Contains("OIL")) return VehicleWorkLineCategory.Oil;
            if (code.Contains("TIRE") || code.Contains("TYRE") || code.Contains("WHEEL"))
                return VehicleWorkLineCategory.Tires;
            if (code.Contains("BRAKE")) return VehicleWorkLineCategory.Brakes;
            if (code.Contains("AC") || code.Contains("A/C")) return VehicleWorkLineCategory.AC;
            if (code.Contains("DIAG")) return VehicleWorkLineCategory.Diagnostic;
            if (code.Contains("BAT")) return VehicleWorkLineCategory.Battery;
            if (code.Contains("SUSP")) return VehicleWorkLineCategory.Suspension;
            if (code.Contains("TRANS") || code.Contains("GEAR")) return VehicleWorkLineCategory.Transmission;
            if (code.Contains("COOL") || code.Contains("RAD")) return VehicleWorkLineCategory.Cooling;
            if (code.Contains("BODY") || code.Contains("PAINT")) return VehicleWorkLineCategory.Body;
        }

        var cat = Normalize(line.ProductCategoryCode);
        if (cat is not null)
        {
            return cat switch
            {
                "OILS" => VehicleWorkLineCategory.Oil,
                "FILTERS" => VehicleWorkLineCategory.Filters,
                "TIRES" => VehicleWorkLineCategory.Tires,
                "PARTS" => VehicleWorkLineCategory.Parts,
                _ => MatchKeywords(line),
            };
        }

        return MatchKeywords(line);
    }

    private static VehicleWorkLineCategory MatchKeywords(LineInput line)
    {
        var text = Normalize($"{line.Description} {line.ProductName}");
        if (text is null) return VehicleWorkLineCategory.General;

        if (ContainsAny(text, "كفر", "كفرات", "إطار", "اطار", "اطارات", "tire", "tyre", "wheel", "rim"))
            return VehicleWorkLineCategory.Tires;
        if (ContainsAny(text, "زيت", "oil", "lube"))
            return VehicleWorkLineCategory.Oil;
        if (ContainsAny(text, "فلتر", "filter"))
            return VehicleWorkLineCategory.Filters;
        if (ContainsAny(text, "فرامل", "فرمل", "brake", "pad", "disc", "rotor"))
            return VehicleWorkLineCategory.Brakes;
        if (ContainsAny(text, "مكيف", "تكييف", "a/c", "ac ", "air condition", "compressor"))
            return VehicleWorkLineCategory.AC;
        if (ContainsAny(text, "بطار", "battery"))
            return VehicleWorkLineCategory.Battery;
        if (ContainsAny(text, "كهرب", "electr", "alternator", "starter", "spark", "coil", "sensor"))
            return VehicleWorkLineCategory.Electrical;
        if (ContainsAny(text, "رديتر", "coolant", "radiator", "thermostat", "water pump"))
            return VehicleWorkLineCategory.Cooling;
        if (ContainsAny(text, "سوائل", "fluid", "atf", "transmission oil"))
            return VehicleWorkLineCategory.Fluids;
        if (ContainsAny(text, "تشخيص", "فحص", "diagn", "scan", "computer"))
            return VehicleWorkLineCategory.Diagnostic;
        if (ContainsAny(text, "قير", "ناقل", "transmission", "clutch", "gearbox"))
            return VehicleWorkLineCategory.Transmission;
        if (ContainsAny(text, "مساعد", "shock", "strut", "suspension", "alignment", "balance"))
            return VehicleWorkLineCategory.Suspension;
        if (ContainsAny(text, "محرك", "engine", "timing", "belt", "head gasket"))
            return VehicleWorkLineCategory.Engine;
        if (ContainsAny(text, "هيكل", "body", "paint", "bumper", "door panel"))
            return VehicleWorkLineCategory.Body;

        if (line.LineType == ServiceOrderLineType.Part)
            return VehicleWorkLineCategory.Parts;
        if (line.LineType == ServiceOrderLineType.Labor)
            return VehicleWorkLineCategory.Labor;

        return VehicleWorkLineCategory.General;
    }

    private static bool ContainsAny(string text, params string[] needles)
    {
        foreach (var needle in needles)
        {
            if (text.Contains(needle, StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();
}
