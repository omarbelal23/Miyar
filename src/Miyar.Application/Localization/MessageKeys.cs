namespace Miyar.Application.Localization;

/// <summary>
/// Every message the system itself writes, as a key. A key is language-neutral; the Arabic and
/// English text lives in <see cref="Messages"/>.
/// </summary>
public static class MessageKeys
{
    public const string InspectionNeedsReadings = "inspection.needs_readings";
    public const string CertificateLabBlockEmpty = "certificate.lab_block_empty";
    public const string CertificateCustomerMissing = "certificate.customer_missing";
    public const string CertificateInspectorMissing = "certificate.inspector_missing";
    public const string InspectionIncompleteReading = "inspection.incomplete_reading";
    public const string StandardNameRequired = "standard.name_required";

    public const string AuthEmailRequired = "auth.email_required";
    public const string AuthInvalidCredentials = "auth.invalid_credentials";
    public const string AuthAccountDisabled = "auth.account_disabled";
    public const string AuthNoDepartment = "auth.no_department";
    public const string AuthPasswordTooShort = "auth.password_too_short";
    public const string AuthCurrentPasswordWrong = "auth.current_password_wrong";
    public const string AuthEmailInvalid = "auth.email_invalid";
    public const string AuthUsernameRequired = "auth.username_required";
    public const string AuthUsernameInvalid = "auth.username_invalid";
    public const string AuthUsernameTaken = "auth.username_taken";
    public const string ComplaintTitleRequired = "complaint.title_required";
    public const string ComplaintDetailsRequired = "complaint.details_required";
    public const string ComplaintResolutionRequired = "complaint.resolution_required";
    public const string ComplaintNotFound = "complaint.not_found";
    public const string AuthEmailTaken = "auth.email_taken";
    public const string AuthRoleInvalid = "auth.role_invalid";
    public const string AuthDepartmentRequired = "auth.department_required";
    public const string AuthCannotSelfDemote = "auth.cannot_self_demote";
    public const string AuthLastAdmin = "auth.last_admin";
    public const string AuthFullNameRequired = "auth.full_name_required";

    public const string DepartmentFieldsRequired = "department.fields_required";
    public const string DepartmentCodeLength = "department.code_length";
    public const string DepartmentCodeTaken = "department.code_taken";
    public const string DepartmentNotFound = "department.not_found";
    public const string DepartmentHasEquipment = "department.has_equipment";
    public const string DepartmentHasUsers = "department.has_users";
    public const string DepartmentInactive = "department.inactive";
    public const string DepartmentAdminOnly = "department.admin_only";

    public const string UserNotFound = "user.not_found";
    public const string UserAdminOnly = "user.admin_only";

    public const string EquipmentNotFound = "equipment.not_found";
    public const string EquipmentFieldsRequired = "equipment.fields_required";
    public const string EquipmentIntervalRange = "equipment.interval_range";
    public const string EquipmentLabelTaken = "equipment.label_taken";
    public const string EquipmentSerialTaken = "equipment.serial_taken";
    public const string EquipmentStateInvalid = "equipment.state_invalid";
    public const string EquipmentImageSize = "equipment.image_size";
    public const string EquipmentImageType = "equipment.image_type";
    public const string EquipmentDeleteAdminOnly = "equipment.delete_admin_only";
    public const string EquipmentDeleteHasRecords = "equipment.delete_has_records";
    public const string EquipmentModifiedBySomeoneElse = "equipment.modified_by_someone_else";
    public const string InspectionFormRequired = "inspection.form_required";

    public const string InspectionVoidAdminOnly = "inspection.void_admin_only";

    public const string InspectionVoidReasonRequired = "inspection.void_reason_required";

    public const string InspectionAlreadyVoided = "inspection.already_voided";
    public const string InspectionFormUnknown = "inspection.form_unknown";
    public const string PeriodMonthRange = "printables.month_range";
    public const string DeviceTypeNameRequired = "device_type.name_required";
    public const string AcceptancePercentRange = "device_type.acceptance_range";

    public const string EquipmentArchiveAdminOnly = "equipment.archive_admin_only";
    public const string EquipmentOtherDepartment = "equipment.other_department";
    public const string EquipmentNoDepartment = "equipment.no_department";
    public const string EquipmentDepartmentRequired = "equipment.department_required";
    public const string EquipmentDepartmentMissing = "equipment.department_missing";

    public const string StateInService = "state.in_service";
    public const string StateNotRecorded = "state.not_recorded";
    public const string StateDueSoon = "state.due_soon";
    public const string StateOverdue = "state.overdue";
    public const string StateOutOfService = "state.out_of_service";

    public const string RoleAdmin = "role.admin";
    public const string RoleUser = "role.user";

    public const string TitleValidation = "title.validation";
    public const string TitleUnauthorized = "title.unauthorized";
    public const string TitleForbidden = "title.forbidden";
    public const string InspectionNotFound = "inspection.not_found";
    public const string InspectionValidityRange = "inspection.validity_range";
    public const string InspectionDateInvalid = "inspection.date_invalid";
    public const string InspectionNotesTooLong = "inspection.notes_too_long";

    /// <summary>A pass over a point outside its limit needs a recorded reason.</summary>
    public const string InspectionOverrideNeedsReason = "inspection.override_needs_reason";
    public const string InspectionAlreadyPassed = "inspection.already_passed";
    public const string CertificateNotFound = "inspection.certificate_not_found";

    public const string FaultNotFound = "fault.not_found";
    public const string FaultDescriptionRequired = "fault.description_required";
    public const string FaultDescriptionTooLong = "fault.description_too_long";
    public const string FaultSeverityInvalid = "fault.severity_invalid";
    public const string FaultAlreadyClosed = "fault.already_closed";
    public const string FaultResolutionTooLong = "fault.resolution_too_long";

    public const string TitleNotFound = "title.not_found";
    public const string TitleConflict = "title.conflict";
    public const string TitleServerError = "title.server_error";
    public const string ErrorUnexpected = "error.unexpected";

    public const string QrPageTitle = "qr.page_title";
    public const string QrLabel = "qr.label";
    public const string QrPartNumber = "qr.part_number";
    public const string QrSerial = "qr.serial";
    public const string QrRange = "qr.range";
    public const string QrAccuracy = "qr.accuracy";
    public const string QrDepartment = "qr.department";
    public const string QrState = "qr.state";
    public const string QrLastCalibrated = "qr.last_calibrated";
    public const string QrNextDue = "qr.next_due";
    public const string QrNeverCalibrated = "qr.never_calibrated";
    public const string QrSignInNote = "qr.sign_in_note";
    public const string QrUnknownDevice = "qr.unknown_device";
    public const string QrNoDate = "qr.no_date";
    public const string QrCertificate = "qr.certificate";
    public const string QrVerifyCertificate = "qr.verify_certificate";
    public const string QrNoCertificate = "qr.no_certificate";
    public const string QrCalValid = "qr.cal_valid";
    public const string QrCalExpired = "qr.cal_expired";
    public const string QrToBeCompleted = "qr.to_be_completed";
}
