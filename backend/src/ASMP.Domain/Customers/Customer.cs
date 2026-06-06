using ASMP.Domain.Common;

namespace ASMP.Domain.Customers;

public sealed class Customer : Entity, IAuditable, ISoftDelete
{
    public CustomerType Type { get; private set; }
    public string DisplayName { get; private set; } = default!;
    public string? DisplayNameAr { get; private set; }
    public string? Email { get; private set; }
    public string? Phone { get; private set; }
    public string? NormalizedPhone { get; private set; }
    public string? TaxNumber { get; private set; }
    public string? Notes { get; private set; }
    public decimal CreditLimit { get; private set; }
    public decimal Balance { get; private set; }

    public DateTime CreatedAt { get; set; }
    public long? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public long? UpdatedBy { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public long? DeletedBy { get; set; }

    private Customer() { }

    public static Result<Customer> Create(
        CustomerType type, string displayName, string? displayNameAr,
        string? email, string? phone, string? taxNumber, string? notes, decimal creditLimit = 0)
    {
        if (string.IsNullOrWhiteSpace(displayName))
            return Error.Validation("Customer.NameRequired", "اسم العميل مطلوب");

        if (creditLimit < 0)
            return Error.Validation("Customer.InvalidCreditLimit", "الحد الائتماني لا يمكن أن يكون سالباً");

        if (string.IsNullOrWhiteSpace(phone))
            return Error.Validation("Customer.PhoneRequired", "رقم الجوال مطلوب");

        if (NormalizePhone(phone) is null)
            return Error.Validation("Customer.InvalidPhone", "رقم الجوال غير صالح (مثال: 05XXXXXXXX)");

        return new Customer
        {
            Type = type,
            DisplayName = displayName.Trim(),
            DisplayNameAr = displayNameAr?.Trim(),
            Email = email?.Trim().ToLowerInvariant(),
            Phone = phone?.Trim(),
            NormalizedPhone = NormalizePhone(phone),
            TaxNumber = taxNumber?.Trim(),
            Notes = notes?.Trim(),
            CreditLimit = creditLimit,
            Balance = 0,
        };
    }

    public Result Update(string displayName, string? displayNameAr, string? email, string? phone,
                         string? taxNumber, string? notes, decimal creditLimit)
    {
        if (string.IsNullOrWhiteSpace(displayName))
            return Error.Validation("Customer.NameRequired", "اسم العميل مطلوب");
        if (creditLimit < 0)
            return Error.Validation("Customer.InvalidCreditLimit", "الحد الائتماني لا يمكن أن يكون سالباً");

        DisplayName = displayName.Trim();
        DisplayNameAr = displayNameAr?.Trim();
        Email = email?.Trim().ToLowerInvariant();
        Phone = phone?.Trim();
        NormalizedPhone = NormalizePhone(phone);
        TaxNumber = taxNumber?.Trim();
        Notes = notes?.Trim();
        CreditLimit = creditLimit;
        return Result.Success();
    }

    public void SoftDelete(long? userId)
    {
        IsDeleted = true;
        DeletedAt = DateTime.UtcNow;
        DeletedBy = userId;
    }

    public static string ExtractDigits(string? phone) =>
        string.IsNullOrWhiteSpace(phone) ? "" : new string(phone.Where(char.IsDigit).ToArray());

    /// <summary>المفتاح المحلي للجوال السعودي: 9 أرقام تبدأ بـ 5 (بدون 0 أو 966).</summary>
    public static string? SaudiMobileKey(string? phone)
    {
        var digits = ExtractDigits(phone);
        if (digits.Length == 0) return null;

        if (digits.StartsWith("966") && digits.Length >= 12)
            digits = digits[3..];
        else if (digits.StartsWith('0') && digits.Length >= 10)
            digits = digits[1..];

        if (!digits.StartsWith('5') || digits.Length < 9)
            return null;

        return digits.Length > 9 ? digits[^9..] : digits;
    }

    public static string? NormalizePhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone)) return null;
        var digits = new string(phone.Where(char.IsDigit).ToArray());
        if (digits.Length == 0) return null;
        // KSA: 05X → +9665X
        if (digits.StartsWith('0') && digits.Length == 10) return "+966" + digits[1..];
        if (digits.StartsWith("966") && digits.Length >= 12) return "+" + digits;
        if (digits.StartsWith('5') && digits.Length == 9)    return "+966" + digits;
        return "+" + digits;
    }
}

public enum CustomerType : byte
{
    Individual = 1,
    Company = 2,
}
