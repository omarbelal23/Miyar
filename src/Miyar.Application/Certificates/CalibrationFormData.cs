namespace Miyar.Application.Certificates;

/// <summary>
/// Everything one printed calibration form needs, gathered once so the renderer never reaches back
/// into the database. The template's switches travel with the data: the same renderer prints the
/// internal one-pager, the unaccredited two-pager and the accredited two-pager, and the row decides
/// which blocks appear.
/// </summary>
public sealed record CalibrationFormData(
    string TemplateCode,
    string TemplateName,
    string? AccreditationBody,
    string? AccreditationNumber,
    string? FooterText,
    bool TwoRuns,
    bool Drift,
    bool Budget,
    int EnvironmentMode,
    string ToleranceBasis,
    string CertificateNumber,
    DateTime IssueDateUtc,
    DateTime CalibrationDateUtc,
    DateTime? DueDateUtc,
    DateTime? ReceivingDateUtc,
    string? Procedure,
    string? Place,
    string? TemperatureLimits,
    string? HumidityLimits,
    FormParty Lab,
    FormParty Customer,
    FormDevice Device,
    FormStandard Standard,
    decimal? TemperatureC,
    decimal? HumidityPercent,
    decimal? TemperatureStartC,
    decimal? TemperatureEndC,
    decimal? ZeroBeforeM1,
    decimal? ZeroBeforeM2,
    decimal? ZeroAfterThirdRun,
    decimal? ReferenceZeroDeviation,
    IReadOnlyList<FormPoint> Points,
    IReadOnlyList<FormSignature> Signatures,
    decimal? Tolerance,
    decimal? AccuracyClassPercent,
    string? Unit,
    string? PreviousCertificateNumber,
    DateTime? PreviousCertificateDateUtc,
    string? VerificationUrl,
    string? VerificationCode,
    bool TraceabilityIncomplete,
    bool DecisionPossible,
    bool BudgetIncomplete = false,
    IReadOnlyList<string>? UnevaluatedComponents = null,
    // The link in the chain: who calibrated the standard itself, and when that certificate was
    // issued. Present only when the lab recorded a standard as a record; otherwise null and the
    // traceability line falls back to the generic sentence.
    string? StandardCalibratedBy = null,
    DateTime? StandardCertificateIssuedAtUtc = null,
    string? StandardCertificateNumber = null);

public sealed record FormParty(string? Name, string? Address, string? Telephones, string? Faxes);

public sealed record FormDevice(
    string? Description,
    string? Code,
    string? SerialNumber,
    string? Range,
    string? Manufacture,
    string? ModelType,
    string? Resolution,
    decimal? AccuracyClassPercent,
    string? AccuracyUnit,
    // The type in English, which is what the printed sheet's Description cell carries. Null until
    // the lab sets it, and the cell prints its placeholder rather than the Arabic register name.
    string? DescriptionEnglish = null);

public sealed record FormStandard(
    string? Description,
    string? Type,
    string? SerialNumber,
    decimal? Uncertainty,
    string? UncertaintyUnit,
    string? Resolution,
    DateTime? DueDateUtc,
    string? Range = null,
    decimal? Accuracy = null,
    string? AccuracyUnit = null);

/// <summary>One nominal point: the runs, and everything computed from them at issue time.</summary>
public sealed record FormPoint(
    int Position,
    decimal? Nominal,
    decimal? Run1,
    decimal? Run2,
    decimal? StandardReading,
    decimal? Mean,
    decimal? Hysteresis,
    decimal? Drift,
    decimal? Error,
    decimal? Resolution,
    decimal? UncertaintyExpanded,
    decimal? UStd,
    decimal? UStdDrift,
    decimal? UTemperature,
    decimal? UStdError,
    decimal? UStdResolution,
    decimal? UZeroDeviation,
    decimal? UHysteresis,
    decimal? UutResolution,
    decimal? UHead,
    decimal? UCombined,
    // The reference standard's second reading at this point, when the lab took one.
    decimal? StandardReading2 = null);

public sealed record FormSignature(int Slot, string Role, string? Position, string? Name);

/// <summary>One form as the app lists it, with the fields it requires.</summary>
public sealed record CertificateTemplateDto(
    string Code,
    string Name,
    string? AccreditationBody,
    string? AccreditationNumber,
    bool RequiresTwoRuns,
    bool RequiresDrift,
    bool RequiresUncertaintyBudget,
    int EnvironmentMode,
    string ToleranceBasis,
    string? DefaultProcedure,
    IReadOnlyList<CertificateTemplateSlotDto> Signatures);

public sealed record CertificateTemplateSlotDto(int Slot, string Role, string? Position);
