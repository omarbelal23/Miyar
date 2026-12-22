namespace Miyar.Application.DeviceTypes;

/// <summary>A kind of device as the register names it, with the acceptance figure it carries.</summary>
public sealed record DeviceTypeDto(
    string Name,
    string DisplayName,
    int DeviceCount,
    decimal? AcceptancePercentFs,
    // The type in English: what the certificate prints in its Description cell. Empty until the lab
    // sets it, and the sheet prints its placeholder rather than the Arabic name.
    string? EnglishName = null);

/// <summary>Set or clear the acceptance percentage for one type. Null clears it.</summary>
public sealed record SetDeviceTypeRequest(string Name, decimal? AcceptancePercentFs, string? EnglishName = null);
