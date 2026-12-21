namespace Miyar.Infrastructure.Printables;

/// <summary>
/// Every word, column and width of the two official sheets, in one place.
///
/// The layout is taken from the lab's own workbooks, not from a form invented here:
///   "حصرأجهزة المصنع معمل الضغوط 2027.xlsx"  -> the equipment register, ن/202/52
///   "خطة المعايرة مجمع المصنع معمل الضغوط 2027.xlsx" -> the annual plan, ن/200/52
/// The procedure line (ACFQP-52-01), the appendix numbers, the column order, the signatory
/// names and the revision/issue numbers all come from those files.
///
/// When the lab sends a photo or a file of the form its administration actually accepts, this
/// file is what gets edited: the drawing code reads everything from here and holds no wording
/// of its own. Two deliberate departures from the workbook are marked "our change": the header
/// names the administration rather than one lab, and the plan's "Cal Area" line says all labs,
/// because the sheet carries every device in the lab.
/// </summary>
internal static class LabFormTemplate
{
    /// <summary>How many devices the workbook fits on one landscape page.</summary>
    public const int DevicesPerPage = 19;

    public const string ProcedureLine = "ACFQP-52-01     إجراء رقم";
    public const string RegisterAppendix = "Appendix 3-3";
    public const string PlanAppendix = "Appendix 3-1";
    public const string RegisterTitle = "سجل حصر معدات  نموذج رقم  ( ن /202/52 )";
    public const string PlanTitle = "خطة المعايرة والصيانه السنوية  نموذج رقم  ( ن /200/52 )";
    public const string PlanEnglishTitle = "CALIBRATION & MAINTAINANCE PLAN FOR YEAR";

    /// <summary>Our change: the workbook named one lab; the sheet carries every device.</summary>
    public const string CalAreaLine = "Calibration area :  all labs";

    public static readonly float[] RegisterWidths =
    {
        4.7f, 25.7f, 9.7f, 7.1f, 6.9f, 8.7f, 15.7f, 8.6f, 14.7f, 5.7f, 5.6f, 7.6f, 10.0f
    };

    public static readonly (string One, string Two, string Three)[] RegisterColumns =
    {
        ("NO", "", ""),
        ("Item Description", "", "أسم الجهاز"),
        ("Code", "كود", "الجهاز"),
        ("P.N", "", "الموديل"),
        ("S.N", "رقم", "المسلسل"),
        ("Range", "", "المدى"),
        ("User", "المسئول", "الإدارة"),
        ("Cal", "Interval", "مدة المعايرة"),
        ("Due date", "تاريخ انتهاء", "المعايرة"),
        ("المركز", "الإدارة", ""),
        ("الأسبوع", "الشهر", ""),
        ("Acceptance", "Criteria", "معايير القبول"),
        ("Remarks", "ملاحظات", "resolution")
    };

    public static readonly float[] PlanWidths =
    {
        5.2f, 29.4f, 9.7f, 4.7f, 6.9f, 8.7f, 15.7f, 7.7f, 4.7f
    };

    public static readonly string[] PlanColumns =
    {
        "NO", "Item Description", "Code", "P.N", "S.N", "Range", "User", "Cal", "Date"
    };

    public static readonly (string Title, string Name)[] RegisterFooter =
    {
        ("الإعداد : مهندس", "الأسم : مهندسة / ولاء محمد محمد"),
        ("المر اجعه : مدير إدارة المعايره", "الأسم : مهندسة / سماح عبد الرازق يوسف"),
        ("الأعتماد : مدير عام المعامل", "الأسم : مهندس / سامح صلاح ثابت")
    };

    public static readonly (string Title, string Name)[] PlanFooter =
    {
        ("الأعتماد : مدير عام المعامل", "الأسم : مهندس / سامح صلاح ثابت"),
        ("المر اجعه : مدير إدارة المعايره", "الأسم : مهندسة / سماح عبد الرازق يوسف"),
        ("الإعداد : مهندس", "الأسم : مهندسة / ولاء محمد محمد")
    };

    public const string SignatureLine = "التوقيع : /";
    public const string Revision = "Rev# (  0  )";
    public const string Issue = "Issue (  5  )";
    public const string RegisterCode = "N/52/202";
    public const string PlanCode = "N/52/200";
}
