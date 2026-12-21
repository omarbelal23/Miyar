using Microsoft.EntityFrameworkCore;
using Miyar.Domain.Entities;

namespace Miyar.Application.Abstractions;

/// <summary>
/// The application layer's view of the database. It only knows it can reach the three
/// aggregate sets and save; it does not know SQLite, SQL Server or EF Core providers.
/// </summary>
public interface IApplicationDbContext
{
    DbSet<Department> Departments { get; }

    DbSet<ReferenceStandard> ReferenceStandards { get; }

    DbSet<User> Users { get; }

    DbSet<Equipment> Equipment { get; }

    DbSet<Inspection> Inspections { get; }

    DbSet<InspectionReading> InspectionReadings { get; }

    DbSet<AuditEntry> AuditEntries { get; }

    DbSet<FaultReport> FaultReports { get; }

    DbSet<EmployeeComplaint> EmployeeComplaints { get; }

    DbSet<AppSetting> AppSettings { get; }


    DbSet<DeviceTypeSetting> DeviceTypeSettings { get; }

    DbSet<CertificateTemplate> CertificateTemplates { get; }

    DbSet<InspectionSignature> InspectionSignatures { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
