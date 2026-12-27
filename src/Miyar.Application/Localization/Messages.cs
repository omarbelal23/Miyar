using System.Globalization;

namespace Miyar.Application.Localization;

/// <summary>
/// The Arabic and English text for every message the system writes, in one table.
/// Nothing user-facing is written as a literal in a service: a service throws a key,
/// and the text is picked here in the caller's language.
/// </summary>
public static class Messages
{
    private static readonly Dictionary<string, (string Ar, string En)> Table = new()
    {
        [MessageKeys.AuthEmailRequired] = ("البريد الإلكتروني وكلمة المرور مطلوبان.", "Email and password are required."),
        [MessageKeys.AuthInvalidCredentials] = ("البريد الإلكتروني أو كلمة المرور غير صحيحة.", "Invalid email or password."),
        [MessageKeys.AuthAccountDisabled] = ("هذا الحساب موقوف. كلّم مسؤول النظام.", "This account is disabled. Contact the administrator."),
        [MessageKeys.AuthNoDepartment] = ("هذا الحساب غير مرتبط بقسم بعد. كلّم مسؤول النظام.", "This account is not assigned to a department yet. Contact the administrator."),
        [MessageKeys.AuthPasswordTooShort] = ("كلمة المرور يجب أن تكون ٨ أحرف على الأقل.", "The password must be at least 8 characters."),
        [MessageKeys.AuthCurrentPasswordWrong] = ("كلمة المرور الحالية غير صحيحة.", "The current password is not correct."),
        [MessageKeys.AuthEmailInvalid] = ("البريد الإلكتروني غير صالح.", "The email address is not valid."),
        [MessageKeys.AuthUsernameRequired] = ("اسم المستخدم مطلوب.", "A username is required."),
        [MessageKeys.AuthUsernameInvalid] = ("اسم المستخدم من 3 إلى 60 حرفًا: حروف وأرقام ونقطة وشرطة فقط.", "A username is 3 to 60 characters: letters, digits, dot, dash or underscore."),
        [MessageKeys.AuthUsernameTaken] = ("اسم المستخدم مستخدم بالفعل.", "That username is already taken."),
        [MessageKeys.ComplaintTitleRequired] = ("عنوان الشكوى مطلوب.", "A complaint title is required."),
        [MessageKeys.ComplaintDetailsRequired] = ("تفاصيل الشكوى مطلوبة.", "The complaint details are required."),
        [MessageKeys.ComplaintResolutionRequired] = ("إجراء الإغلاق مطلوب.", "A resolution is required to close a complaint."),
        [MessageKeys.ComplaintNotFound] = ("الشكوى غير موجودة.", "Complaint not found."),
        [MessageKeys.AuthEmailTaken] = ("البريد الإلكتروني «{0}» مستخدم بالفعل.", "The email address '{0}' is already in use."),
        [MessageKeys.AuthRoleInvalid] = ("الدور لازم يكون Admin أو User.", "Role must be either 'Admin' or 'User'."),
        [MessageKeys.AuthDepartmentRequired] = ("لازم تحدد قسم للمستخدم.", "A department is required for a normal user."),
        [MessageKeys.AuthCannotSelfDemote] = ("مش ممكن تشيل صلاحية الأدمن من حسابك أو توقفه بنفسك.", "You cannot remove your own admin role or disable your own account."),
        [MessageKeys.AuthLastAdmin] = ("ده آخر حساب أدمن شغّال. لازم يفضل أدمن ونشط، وإلا مفيش حد هيدخل النظام.", "This is the last active admin. It must stay an active admin, or nobody can sign in."),
        [MessageKeys.AuthFullNameRequired] = ("الاسم والبريد الإلكتروني مطلوبان.", "Full name and email are required."),

        [MessageKeys.DepartmentFieldsRequired] = ("الاسم بالعربي والإنجليزي والكود مطلوبين.", "NameAr, NameEn and Code are required."),
        [MessageKeys.DepartmentCodeLength] = ("الكود لازم يكون بين حرفين و١٢ حرف.", "Code must be between 2 and 12 characters."),
        [MessageKeys.DepartmentCodeTaken] = ("فيه قسم تاني بالكود «{0}».", "A department with code '{0}' already exists."),
        [MessageKeys.InspectionNeedsReadings] = ("مفيش قراءة واحدة مسجّلة. الشهادة لازم تحمل قياسًا.", "No reading recorded. A certificate has to carry a measurement."),
        [MessageKeys.CertificateLabBlockEmpty] = ("بيانات المعمل ناقصة: الاسم أو العنوان مش مسجّل في بيانات المعمل، والشهادة ما ينفعش تُصدر وفيها خانة المعمل فاضية. سجّل بيانات المعمل الأول من صفحة بيانات المعمل.", "The laboratory details are incomplete: the lab name or address is not filled in, and a certificate cannot be issued with an empty laboratory block. Fill in the laboratory details first."),
        [MessageKeys.CertificateCustomerMissing] = ("الشهادة ما ينفعش تُصدر وخانة العميل فاضية: القسم اللي الجهاز تابع له مالوش اسم مسجّل. سجّل اسم القسم الأول من صفحة الأقسام.", "A certificate cannot be issued with an empty customer block: the department that owns this device has no name recorded. Fill in the department name first."),
        [MessageKeys.CertificateInspectorMissing] = ("الشهادة ما ينفعش تُصدر باسم حساب افتراضي أو بلا اسم: اسم الفاحص اللي بيتطبع على الشهادة هو اسم حسابك، وحسابك لسه باسم النظام. غيّر اسمك من صفحة حسابي الأول، وبعدها اطبع الشهادة.", "A certificate cannot be issued under a default account or with no name: the name printed as the inspector is your account name, and your account still carries the system default. Change your name on the My account page first, then print the certificate."),
        [MessageKeys.InspectionIncompleteReading] = ("في نقطة فيها قيمة واحدة بس. اكتب المرجع والقراءة مع بعض.", "A point has only one of its two values. Fill both."),
        [MessageKeys.StandardNameRequired] = ("المعيار المرجعي لازم يكون له اسم.", "A reference standard needs a name."),
        [MessageKeys.DepartmentNotFound] = ("القسم رقم {0} غير موجود.", "Department {0} was not found."),
        [MessageKeys.DepartmentHasEquipment] = ("القسم ده لسه فيه أجهزة. انقل الأجهزة أو شيلها الأول.", "This department still has equipment. Move or remove the equipment first."),
        [MessageKeys.DepartmentHasUsers] = ("القسم ده لسه فيه مستخدمين مفعّلين. انقلهم أو وقّفهم الأول.", "This department still has active users. Move or disable them first."),
        [MessageKeys.DepartmentInactive] = ("القسم ده غير مفعّل.", "This department is not active."),
        [MessageKeys.DepartmentAdminOnly] = ("إدارة الأقسام للمسؤول فقط.", "Only an administrator can manage departments."),

        [MessageKeys.InspectionNotFound] = ("سجل الفحص رقم {0} غير موجود.", "Inspection {0} was not found."),
        [MessageKeys.InspectionValidityRange] = ("مدة الصلاحية لازم تكون بين يوم و١٠ سنوات.", "The validity interval must be between 1 day and 10 years."),
        [MessageKeys.InspectionDateInvalid] = ("تاريخ الفحص غير منطقي. اختار تاريخ النهارده أو تاريخ سابق.", "That inspection date does not make sense. Pick today or an earlier date."),
        [MessageKeys.InspectionNotesTooLong] = ("الملاحظات أطول من المسموح (٢٠٠٠ حرف).", "The notes are longer than allowed (2000 characters)."),
        [MessageKeys.InspectionOverrideNeedsReason] = ("في نقطة برّه حد القبول، فمش ينفع تسجّلها ناجحة من غير سبب. اكتب سبب القبول، أو سجّلها راسبة.", "A measurement point is outside its limit, so it cannot be recorded as a pass without a reason. Write the reason, or record it as a failure."),
        [MessageKeys.InspectionAlreadyPassed] = ("الجهاز ده سليم بالفعل. سجّل فحص جديد بدل ما تعيد اعتماده.", "This device is already in service. Record a new inspection instead of re-approving it."),
        [MessageKeys.CertificateNotFound] = ("شهادة الفحص رقم {0} غير موجودة.", "Certificate {0} was not found."),

        [MessageKeys.FaultNotFound] = ("بلاغ العطل رقم {0} غير موجود.", "Fault report {0} was not found."),
        [MessageKeys.FaultDescriptionRequired] = ("اكتب وصف العطل.", "Describe the fault."),
        [MessageKeys.FaultDescriptionTooLong] = ("وصف العطل أطول من المسموح (٢٠٠٠ حرف).", "The fault description is longer than allowed (2000 characters)."),
        [MessageKeys.FaultSeverityInvalid] = ("الخطورة لازم تكون Low أو Medium أو High.", "Severity must be Low, Medium or High."),
        [MessageKeys.FaultAlreadyClosed] = ("البلاغ رقم {0} مغلق بالفعل.", "Fault report {0} is already closed."),
        [MessageKeys.FaultResolutionTooLong] = ("ملاحظات الإغلاق أطول من المسموح (٢٠٠٠ حرف).", "The closing note is longer than allowed (2000 characters)."),

        [MessageKeys.UserNotFound] = ("المستخدم رقم {0} غير موجود.", "User {0} was not found."),
        [MessageKeys.UserAdminOnly] = ("إدارة المستخدمين للمسؤول فقط.", "Only an administrator can manage users."),

        [MessageKeys.EquipmentNotFound] = ("الجهاز «{0}» غير موجود.", "Equipment '{0}' was not found."),
        [MessageKeys.EquipmentFieldsRequired] = ("الليبل والسيريال ورقم القطعة والمدى والدقة مطلوبين.", "Label, serial number, part number, range and accuracy are required."),
        [MessageKeys.EquipmentIntervalRange] = ("مدة المعايرة لازم تكون بين يوم و٣٦٥٠ يوم.", "Calibration interval must be between 1 and 3650 days."),
        [MessageKeys.EquipmentLabelTaken] = ("فيه جهاز تاني بالليبل «{0}».", "Equipment with label '{0}' already exists."),
        [MessageKeys.EquipmentSerialTaken] = ("فيه جهاز تاني بالسيريال «{0}».", "Equipment with serial number '{0}' already exists."),
        [MessageKeys.EquipmentStateInvalid] = ("الحالة لازم تكون InService أو DueSoon أو Overdue أو OutOfService.", "State must be InService, DueSoon, Overdue or OutOfService."),
        [MessageKeys.EquipmentImageSize] = ("الصورة لازم تكون أكبر من صفر وأقل من ٥ ميجا.", "The image must be larger than 0 and no more than 5 MB."),
        [MessageKeys.EquipmentImageType] = ("الصور المسموحة JPEG أو PNG أو WebP.", "Only JPEG, PNG or WebP images are accepted."),
        [MessageKeys.EquipmentDeleteAdminOnly] = ("حذف الأجهزة للمسؤول فقط.", "Only an administrator can delete equipment."),
        [MessageKeys.PeriodMonthRange] = ("الشهر لازم يكون من 1 إلى 12.", "The month must be between 1 and 12."),
        [MessageKeys.DeviceTypeNameRequired] = ("نوع الجهاز مطلوب.", "A device type is required."),
        [MessageKeys.AcceptancePercentRange] = ("نسبة القبول لازم تكون أكبر من صفر وحتى 100.", "The acceptance percentage must be greater than 0 and at most 100."),
        [MessageKeys.EquipmentArchiveAdminOnly] = ("أرشفة الأجهزة واستعادتها للمسؤول فقط.", "Only an administrator can archive or restore equipment."),
        [MessageKeys.InspectionVoidAdminOnly] = ("إلغاء شهادة قرار مدير المعمل: الشهادة ممكن تكون في يد عميل.", "Cancelling a certificate is the lab administrator's decision: the sheet may be in a client's hands."),
        [MessageKeys.InspectionVoidReasonRequired] = ("اكتب سبب الإلغاء. السبب هو اللي بيفضل مكتوب على الشهادة بعد كده.", "Type the reason for cancelling. That reason is what stays on the certificate."),
        [MessageKeys.InspectionAlreadyVoided] = ("الشهادة ملغية بالفعل.", "This certificate is already cancelled."),
        [MessageKeys.InspectionFormRequired] = ("اختر نموذج الشهادة قبل إصدارها: النموذج يحدد ما تطبعه الشهادة.", "Choose the certificate form before issuing it: the form decides what the certificate prints."),
        [MessageKeys.InspectionFormUnknown] = ("نموذج الشهادة المطلوب غير موجود.", "The certificate form asked for does not exist."),
        [MessageKeys.EquipmentModifiedBySomeoneElse] = ("عُدّل هذا الجهاز من مستخدم آخر أثناء تحريرك. أعد تحميل الصفحة لترى التعديل الأخير.", "Someone else changed this device while you were editing it. Reload to see their version."),
        [MessageKeys.EquipmentDeleteHasRecords] = ("لا يمكن حذف جهاز له سجلات فحص أو بلاغات أعطال. أوقفه عن الخدمة بدلًا من حذفه.", "This device has inspection or fault records, so it cannot be deleted. Take it out of service instead."),
        [MessageKeys.EquipmentOtherDepartment] = ("تقدر تضيف أجهزة لقسمك بس.", "You can only add equipment to your own department."),
        [MessageKeys.EquipmentNoDepartment] = ("حسابك غير مرتبط بقسم.", "Your account is not assigned to a department."),
        [MessageKeys.EquipmentDepartmentRequired] = ("لازم تحدد القسم.", "DepartmentId is required."),
        [MessageKeys.EquipmentDepartmentMissing] = ("القسم رقم {0} غير موجود أو غير مفعّل.", "Department {0} was not found or is not active."),

        [MessageKeys.StateInService] = ("قيد التشغيل", "In service"),
        [MessageKeys.StateNotRecorded] = ("لم تُسجَّل معايرة", "No calibration recorded yet"),
        [MessageKeys.StateDueSoon] = ("معايرة قريبة", "Due soon"),
        [MessageKeys.StateOverdue] = ("متأخر عن المعايرة", "Overdue"),
        [MessageKeys.StateOutOfService] = ("خارج الخدمة", "Out of service"),

        [MessageKeys.RoleAdmin] = ("مسؤول", "Admin"),
        [MessageKeys.RoleUser] = ("مستخدم", "User"),

        [MessageKeys.TitleValidation] = ("بيانات غير صحيحة", "Validation failed"),
        [MessageKeys.TitleUnauthorized] = ("غير مصرح", "Unauthorized"),
        [MessageKeys.TitleForbidden] = ("ممنوع", "Forbidden"),
        [MessageKeys.TitleNotFound] = ("غير موجود", "Not found"),
        [MessageKeys.TitleConflict] = ("تعارض", "Conflict"),
        [MessageKeys.TitleServerError] = ("خطأ غير متوقع", "Unexpected error"),
        [MessageKeys.ErrorUnexpected] = ("لم يكتمل الطلب. أعد المحاولة مرة واحدة، وإن تكرر فالملف يحتاج نظرة قبل رفعه من جديد.", "The request did not complete. Try once more; if it happens again, the file needs a look before you upload it again."),

        [MessageKeys.QrPageTitle] = ("بطاقة الجهاز", "Device card"),
        [MessageKeys.QrLabel] = ("الليبل", "Label"),
        [MessageKeys.QrPartNumber] = ("رقم القطعة", "Part number"),
        [MessageKeys.QrSerial] = ("السيريال", "Serial number"),
        [MessageKeys.QrRange] = ("المدى", "Range"),
        [MessageKeys.QrAccuracy] = ("الدقة", "Accuracy"),
        [MessageKeys.QrDepartment] = ("القسم", "Department"),
        [MessageKeys.QrState] = ("حالة المعايرة", "Calibration state"),
        [MessageKeys.QrLastCalibrated] = ("آخر معايرة", "Last calibrated"),
        [MessageKeys.QrCertificate] = ("رقم الشهادة", "Certificate"),
        [MessageKeys.QrVerifyCertificate] = ("تحقق من الشهادة", "Verify the certificate"),
        [MessageKeys.QrNoCertificate] = ("مفيش شهادة مسجّلة على الجهاز ده.", "No certificate recorded for this device yet."),
        [MessageKeys.QrCalValid] = ("سارية", "In calibration"),
        [MessageKeys.QrCalExpired] = ("منتهية", "Out of calibration"),
        [MessageKeys.QrToBeCompleted] = ("— (يُستكمل)", "— (to be completed)"),
        [MessageKeys.QrNextDue] = ("المعايرة القادمة", "Next due"),
        [MessageKeys.QrNeverCalibrated] = ("لم تُسجل معايرة بعد", "Not calibrated yet"),
        [MessageKeys.QrSignInNote] = ("سجّل الدخول من تطبيق معيار لتسجيل معايرة أو مشاهدة السجل الكامل.", "Sign in to Miyar to record a calibration or see the full history."),
        [MessageKeys.QrUnknownDevice] = ("الجهاز غير معروف أو الكود غير صحيح.", "Unknown device or invalid code."),
        [MessageKeys.QrNoDate] = ("—", "—")
    };

    /// <summary>Resolve a key. An unknown key returns the key itself, so a missing line is visible, not silent.</summary>
    public static string Get(string key, Language language, params object[] args)
    {
        if (!Table.TryGetValue(key, out var entry))
        {
            return key;
        }

        var template = language == Language.Ar ? entry.Ar : entry.En;

        return args.Length == 0
            ? template
            : string.Format(CultureInfo.InvariantCulture, template, args);
    }

    public static string Ar(string key, params object[] args) => Get(key, Language.Ar, args);

    public static string En(string key, params object[] args) => Get(key, Language.En, args);

    /// <summary>The state label in both languages, so a client can show either without translating.</summary>
    public static (string Ar, string En) StateLabels(Domain.Enums.CalibrationState state) => state switch
    {
        Domain.Enums.CalibrationState.DueSoon => (Ar(MessageKeys.StateDueSoon), En(MessageKeys.StateDueSoon)),
        Domain.Enums.CalibrationState.Overdue => (Ar(MessageKeys.StateOverdue), En(MessageKeys.StateOverdue)),
        Domain.Enums.CalibrationState.OutOfService => (Ar(MessageKeys.StateOutOfService), En(MessageKeys.StateOutOfService)),
        Domain.Enums.CalibrationState.NotRecorded => (Ar(MessageKeys.StateNotRecorded), En(MessageKeys.StateNotRecorded)),
        _ => (Ar(MessageKeys.StateInService), En(MessageKeys.StateInService))
    };

    public static (string Ar, string En) RoleLabels(Domain.Enums.UserRole role) => role switch
    {
        Domain.Enums.UserRole.Admin => (Ar(MessageKeys.RoleAdmin), En(MessageKeys.RoleAdmin)),
        _ => (Ar(MessageKeys.RoleUser), En(MessageKeys.RoleUser))
    };
}
