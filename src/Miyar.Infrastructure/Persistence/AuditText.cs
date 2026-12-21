namespace Miyar.Infrastructure.Persistence;

/// <summary>
/// The audit trail is read by people in Arabic, so it is written in Arabic: field names, the
/// words around a record, and true/false. A field this map does not know keeps its technical
/// name rather than inventing a translation, so nothing is ever mislabelled.
/// </summary>
internal static class AuditText
{
    private static readonly Dictionary<string, string> FieldNames = new(StringComparer.Ordinal)
    {
        // device
        ["Label"] = "اسم الجهاز",
        ["SerialNumber"] = "الرقم التسلسلي",
        ["PartNumber"] = "رقم القطعة",
        ["Range"] = "المدى",
        ["Accuracy"] = "الدقة",
        ["CalibrationIntervalDays"] = "دورة المعايرة (أيام)",
        ["LastCalibratedAtUtc"] = "آخر معايرة",
        ["NextDueAtUtc"] = "الاستحقاق القادم",
        ["IsOutOfService"] = "خارج الخدمة",
        ["IsArchived"] = "مؤرشف",
        ["ImagePath"] = "صورة الجهاز",
        ["State"] = "الحالة",
        ["Version"] = "الإصدار",

        // inspection
        ["Passed"] = "النتيجة",
        ["ValidityDays"] = "صلاحية الشهادة (أيام)",
        ["Notes"] = "ملاحظات",
        ["InspectedAtUtc"] = "تاريخ المعايرة",
        ["CertificateNumber"] = "رقم الشهادة",
        ["InspectorUserId"] = "الفاحص",
        ["InspectorName"] = "اسم الفاحص",

        // account
        ["FullName"] = "الاسم",
        ["Username"] = "اسم المستخدم",
        ["Email"] = "البريد",
        ["Role"] = "الصلاحية",
        ["Address"] = "العنوان",
        ["HireYear"] = "سنة التعيين",
        ["IsActive"] = "الحساب نشط",
        ["PasswordHash"] = "كلمة المرور",
        ["LastLoginAtUtc"] = "آخر دخول",

        // department
        ["NameAr"] = "الاسم بالعربية",
        ["NameEn"] = "الاسم بالإنجليزية",
        ["Code"] = "الكود",

        // faults
        ["Description"] = "وصف العطل",
        ["Severity"] = "الخطورة",
        ["IsClosed"] = "مغلق",
        ["Resolution"] = "ما تم بشأنه",
        ["ClosedAtUtc"] = "وقت الإغلاق",
        ["ClosedByUserId"] = "أغلقه",
        ["ClosedByName"] = "أغلقه",

        // shared
        ["DepartmentId"] = "القسم",
        ["EquipmentId"] = "الجهاز",
        ["UserId"] = "المستخدم",
        ["CreatedAtUtc"] = "تاريخ الإنشاء",
        ["UpdatedAtUtc"] = "آخر تعديل"
    };

    private static readonly Dictionary<string, string> WordValues = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Admin"] = "مسؤول",
        ["User"] = "فني",
        ["InService"] = "قيد التشغيل",
        ["DueSoon"] = "معايرة قريبة",
        ["Overdue"] = "متأخر عن المعايرة",
        ["OutOfService"] = "خارج الخدمة",
        ["Low"] = "منخفضة",
        ["Medium"] = "متوسطة",
        ["High"] = "عالية"
    };

    /// <summary>The Arabic name of a stored field, or the field's own name when unknown.</summary>
    public static string Field(string propertyName) =>
        FieldNames.TryGetValue(propertyName, out var label) ? label : propertyName;

    /// <summary>One value as it should read in the trail: dates as dates, booleans as yes and no.</summary>
    public static string Value(object? value) => value switch
    {
        null => "—",
        bool flag => flag ? "نعم" : "لا",
        DateTime moment => moment.ToString("yyyy-MM-dd HH:mm"),
        string text when WordValues.TryGetValue(text, out var word) => word,
        _ => value.ToString() ?? "—"
    };

    /// <summary>A single field's change, written as a sentence a reader can follow.</summary>
    public static string Change(string propertyName, object? before, object? after) =>
        $"{Field(propertyName)} من {Value(before)} إلى {Value(after)}";
}
