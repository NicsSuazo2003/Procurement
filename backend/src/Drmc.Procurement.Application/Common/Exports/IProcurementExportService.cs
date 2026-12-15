using Drmc.Procurement.Application.Features.APP.DTO;
using Drmc.Procurement.Application.Features.PPMPs.DTO;

namespace Drmc.Procurement.Application.Common.Exports;

public enum APPExportFormat
{
    DrmcOfficial = 0,
    GppbNgpa24Col = 1
}

public sealed record PPMPExportSignatoryInfo(
    string? UnitHeadName,
    string? UnitHeadPosition);

public sealed record APPExportContext(
    int PlanningYear,
    IReadOnlyDictionary<int, string> CategoryNames);

public interface IProcurementExportService
{
    byte[] ExportPPMPWorkbook(
        PPMPDetailDto ppmp,
        PPMPExportSignatoryInfo? unitHead = null);

    byte[] ExportAPPWorkbook(
        APPDetailDto app,
        APPExportContext context,
        APPExportFormat format);
}
