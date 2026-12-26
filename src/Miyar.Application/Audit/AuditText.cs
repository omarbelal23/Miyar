namespace Miyar.Application.Audit;

/// <summary>
/// The audit trail is read by people in Arabic: field names, the words around a record, and
/// true/false. New rows are written in Arabic. Rows written before that are stored exactly as
/// they were and translated here, at the moment they are read, because an audit trail that is
/// edited to look better is no longer evidence.
/// </summary>
public static class AuditText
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

        // device register fields
        ["DeviceCode"] = "رقم القطعة",
        ["DeviceType"] = "نوع الجهاز",
        ["Workshop"] = "الورشة",
        ["RangeFrom"] = "بداية المدى",
        ["RangeTo"] = "نهاية المدى",
        ["Unit"] = "الوحدة",
        ["AcceptanceCriteria"] = "حد القبول",
        ["Resolution"] = "القراءة",
        ["IntervalMonths"] = "دورة المعايرة (شهور)",
        ["DueMonth"] = "شهر الاستحقاق",
        ["DueYear"] = "سنة الاستحقاق",
        ["PlanYear"] = "سنة الخطة",
        ["PlanWeek"] = "أسبوع الخطة",
        ["CentreCode"] = "كود المركز",
        ["ActivityCode"] = "كود النشاط",
        ["ClassificationCode"] = "كود التصنيف",
        ["RankCode"] = "كود الرتبة",
        ["RepairCode"] = "كود الإصلاح",
        ["RepairState"] = "حالة الإصلاح",
        ["CalibrationLocation"] = "مكان المعايرة الأولى",
        // The five that came in with the البيانات الأساسية work and were still printing as Latin
        // property names inside an Arabic sentence in the audit log.
        ["CalibrationLocation2"] = "مكان المعايرة الثانية",
        ["CalibrationWeek"] = "أسبوع المعايرة الأولى",
        ["CalibrationYear"] = "سنة المعايرة الأولى",
        ["CalibrationWeek2"] = "أسبوع المعايرة الثانية",
        ["CalibrationYear2"] = "سنة المعايرة الثانية",
        ["Manufacture"] = "الشركة المصنعة",
        ["ModelType"] = "الموديل",
        ["SupplierName"] = "المورد",
        ["ItemName"] = "الصنف",
        ["SerialNumber"] = "الرقم المسلسل",
        ["PartNumber"] = "رقم القطعة",
        ["LastCalibratedAtUtc"] = "تاريخ آخر معايرة",
        ["NextDueAtUtc"] = "تاريخ الاستحقاق",
        ["CalibratingEngineer"] = "مهندس المعايرة",
        ["ResponsibleName"] = "المسؤول",
        ["ResponsibleRegisterNumber"] = "رقم سجل المسؤول",
        ["PurchaseDate"] = "تاريخ الشراء",
        ["ServiceStartDate"] = "تاريخ بدء الخدمة",
        ["LastCalibrationDate"] = "آخر معايرة (من السجل)",
        ["LastReportDate"] = "آخر تقرير",
        ["HasDuplicateCode"] = "كود مكرر",
        ["SourcePage"] = "صفحة المصدر",
        ["SourceRow"] = "سطر المصدر",
        ["QrToken"] = "رمز الاستجابة",
        ["ArchivedAtUtc"] = "الأرشفة",
        ["DeviceWasOutOfService"] = "كان خارج الخدمة",

        // faults and complaints
        ["Title"] = "العنوان",
        ["Details"] = "التفاصيل",
        ["ReportedAtUtc"] = "وقت الإبلاغ",
        ["ReportedByUserId"] = "أبلغ عنه",
        ["ReportedByName"] = "أبلغ عنه",
        ["ResolvedAtUtc"] = "وقت الحل",
        ["IsResolved"] = "تم الحل",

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

    private static readonly string[] Months =
    {
        "يناير", "فبراير", "مارس", "أبريل", "مايو", "يونيو",
        "يوليو", "أغسطس", "سبتمبر", "أكتوبر", "نوفمبر", "ديسمبر"
    };

    private static readonly TimeZoneInfo LabZone = ResolveLabZone();

    /// <summary>One value as it should read in the trail: dates as dates, booleans as yes and no.</summary>
    public static string Value(object? value) => value switch
    {
        null => "لم يكن محددًا",
        bool flag => flag ? "نعم" : "لا",
        DateTime moment => Moment(moment),
        string text => Text(text),
        _ => value.ToString() ?? "لم يكن محددًا"
    };

    /// <summary>A value that was stored as text: a date still reads as a date, an empty mark as words.</summary>
    private static string Text(string raw)
    {
        var text = raw.Trim().Trim('«', '»').Trim();

        if (text.Length == 0 || text is "—" or "-" or "null")
        {
            return "لم يكن محددًا";
        }

        if (text == "[changed]")
        {
            return "تغيّرت";
        }

        if (DateTime.TryParseExact(
                text,
                new[] { "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd HH:mm", "yyyy-MM-ddTHH:mm:ss" },
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None,
                out var stored))
        {
            return Moment(stored);
        }

        if (WordValues.TryGetValue(text, out var word))
        {
            return word;
        }

        return text;
    }

    /// <summary>
    /// A moment as the lab reads a clock: the stored time is UTC, the paper and the screens are
    /// Cairo time, and a trail that prints the wrong hour is a trail nobody trusts.
    /// </summary>
    public static string Moment(DateTime stored)
    {
        var utc = DateTime.SpecifyKind(stored, DateTimeKind.Utc);
        var local = TimeZoneInfo.ConvertTimeFromUtc(utc, LabZone);

        return $"{local.Day} {Months[local.Month - 1]} {local.Year}، {local:HH:mm}";
    }

    /// <summary>A single field's change, written as a sentence a reader can follow.</summary>
    public static string Change(string propertyName, object? before, object? after) =>
        $"{Field(propertyName)}: من «{Value(before)}» إلى «{Value(after)}»";

    /// <summary>
    /// A department being archived reads as one fact, not as three columns: the whole point of the
    /// line is that this department left the list on that day.
    /// </summary>
    public static string Archived(string name, DateTime? when) =>
        $"أُرشف قسم «{name}» في {Moment(when ?? DateTime.UtcNow)}؛ بقي محفوظًا واختفى من القوائم";

    /// <summary>
    /// Reads a stored summary the way a person should see it, without touching the stored text.
    /// A row written before the labels existed reads "DeviceType من — إلى عداد ضغط مركز"; here it
    /// reads "نوع الجهاز: من «لم يكن محددًا» إلى «عداد ضغط مركز»". A row that is already Arabic
    /// passes through untouched, so this is safe to run on every row.
    /// </summary>
    public static string Translate(string? stored)
    {
        if (string.IsNullOrWhiteSpace(stored))
        {
            return string.Empty;
        }

        var parts = stored.Split(new[] { ';', '؛' }, StringSplitOptions.RemoveEmptyEntries);
        var translated = new List<string>(parts.Length);

        foreach (var raw in parts)
        {
            var segment = raw.Trim();

            if (segment.Length == 0)
            {
                continue;
            }

            translated.Add(TranslateSegment(segment));
        }

        return translated.Count == 0 ? stored : string.Join("؛ ", translated);
    }

    private static string TranslateSegment(string segment)
    {
        // Already in the readable shape: an Arabic label with quoted values.
        if (segment.Contains('«'))
        {
            return segment;
        }

        var match = System.Text.RegularExpressions.Regex.Match(
            segment,
            @"^(?<field>[A-Za-z][A-Za-z0-9]*)\s*(?::\s*)?(?:(?<before>.*?)\s*(?:->|←|إلى)\s*(?<after>.*))?$");

        if (!match.Success)
        {
            return TranslateArabic(segment);
        }

        var label = Field(match.Groups["field"].Value);

        if (!match.Groups["after"].Success || match.Groups["after"].Value.Length == 0)
        {
            var single = match.Groups["before"].Value;
            return string.IsNullOrWhiteSpace(single) ? segment : $"{label}: صارت «{Value(single)}»";
        }

        var before = match.Groups["before"].Value.Trim().TrimEnd(':').Trim();
        var after = match.Groups["after"].Value;

        // The stored shape is "Field من before إلى after": the leading من belongs to the sentence,
        // not to the value, so it is dropped before the value is read.
        if (before.StartsWith("من ", StringComparison.Ordinal))
        {
            before = before[3..].Trim();
        }

        return $"{label}: من «{Value(before)}» إلى «{Value(after)}»";
    }

    /// <summary>A legacy row whose field name is already Arabic but whose values are still raw.</summary>
    private static string TranslateArabic(string segment)
    {
        var match = System.Text.RegularExpressions.Regex.Match(
            segment,
            @"^(?<label>.+?)\s*(?::\s*)?من\s*(?<before>.*?)\s*إلى\s*(?<after>.*)$");

        if (!match.Success)
        {
            return segment;
        }

        return $"{match.Groups["label"].Value.Trim()}: من «{Value(match.Groups["before"].Value)}» إلى «{Value(match.Groups["after"].Value)}»";
    }

    private static TimeZoneInfo ResolveLabZone()
    {
        foreach (var id in new[] { "Africa/Cairo", "Egypt Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        return TimeZoneInfo.CreateCustomTimeZone("MiyarLab", TimeSpan.FromHours(2), "Miyar lab", "Miyar lab");
    }
}
