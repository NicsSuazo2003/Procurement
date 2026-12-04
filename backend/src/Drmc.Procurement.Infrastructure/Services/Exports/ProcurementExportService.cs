using ClosedXML.Excel;
using Drmc.Procurement.Application.Common.Exports;
using Drmc.Procurement.Application.Features.APP.DTO;
using Drmc.Procurement.Application.Features.PPMPs.DTO;
using Microsoft.Extensions.Options;

namespace Drmc.Procurement.Infrastructure.Services.Exports;

public sealed class ProcurementExportService(
    IOptions<AgencyProfileOptions> agencyOptions) : IProcurementExportService
{
    private readonly AgencyProfileOptions _agency = agencyOptions.Value;

    public byte[] ExportPPMPWorkbook(
        PPMPDetailDto ppmp,
        PPMPExportSignatoryInfo? unitHead = null)
    {
        using var workbook = new XLWorkbook();
        var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var catalogueGroups = ppmp.Items
            .Where(i => i.ItemId.HasValue)
            .GroupBy(i => string.IsNullOrWhiteSpace(i.CategoryName) ? "General" : i.CategoryName)
            .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase);

        foreach (var group in catalogueGroups)
        {
            var sheetName = CreateUniqueSheetName(group.Key, usedNames);
            WritePPMPSheet(workbook.Worksheets.Add(sheetName), ppmp, group.ToList(), group.Key, unitHead, isAdditionalSheet: false);
        }

        var customItems = ppmp.Items.Where(i => !i.ItemId.HasValue).ToList();
        if (customItems.Count > 0 || !workbook.Worksheets.Any())
        {
            var sheetName = CreateUniqueSheetName("Additional Sheet", usedNames);
            WritePPMPSheet(workbook.Worksheets.Add(sheetName), ppmp, customItems, "Additional Sheet (Off-Template)", unitHead, isAdditionalSheet: true);
        }

        return SaveWorkbookToBytes(workbook);
    }

    public byte[] ExportAPPWorkbook(
        APPDetailDto app,
        APPExportContext context,
        APPExportFormat format)
    {
        using var workbook = new XLWorkbook();

        if (format == APPExportFormat.GppbNgpa24Col)
        {
            WriteAPPNgpa24ColSheets(workbook, app, context);
        }
        else
        {
            WriteAPPOfficialSheet(workbook, app, context);
        }

        return SaveWorkbookToBytes(workbook);
    }

    private static void WritePPMPSheet(
        IXLWorksheet ws,
        PPMPDetailDto ppmp,
        IReadOnlyList<PPMPItemDto> items,
        string categoryLabel,
        PPMPExportSignatoryInfo? unitHead,
        bool isAdditionalSheet)
    {
        var teamColumns = items
            .SelectMany(i => i.TeamAllocations)
            .Select(t => string.IsNullOrWhiteSpace(t.TeamCode) ? t.TeamName : t.TeamCode)
            .Where(code => !string.IsNullOrWhiteSpace(code))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(code => code, StringComparer.OrdinalIgnoreCase)
            .ToList();

        // Column layout:
        // 1: Desc, 2: Type, 3: Qty, [4..3+T: Teams], UnitCol, UnitPriceCol, ModeCol, PreProcCol, StartCol, EndCol, DeliveryCol, SourceCol, BudgetCol, DocsCol, RemarksCol
        var qtyCol = 3;
        var unitCol = 4 + teamColumns.Count;
        var unitPriceCol = unitCol + 1;
        var modeCol = unitPriceCol + 1;
        var preProcCol = modeCol + 1;
        var startCol = preProcCol + 1;
        var endCol = startCol + 1;
        var deliveryCol = endCol + 1;
        var sourceCol = deliveryCol + 1;
        var budgetCol = sourceCol + 1;
        var docsCol = budgetCol + 1;
        var remarksCol = docsCol + 1;
        var lastCol = remarksCol;

        // Top Reference Box (HOP-QR-PRO-001)
        ws.Cell(1, lastCol - 1).Value = "Reference Code:";
        ws.Cell(1, lastCol).Value = "HOP-QR-PRO-001";
        ws.Cell(2, lastCol - 1).Value = "Revision No.:";
        ws.Cell(2, lastCol).Value = "0";
        ws.Cell(3, lastCol - 1).Value = "Effective Date:";
        ws.Cell(3, lastCol).Value = "January 1, 2026";
        ws.Range(1, lastCol - 1, 3, lastCol).Style.Font.FontSize = 9;
        ws.Range(1, lastCol - 1, 3, lastCol - 1).Style.Font.Bold = true;

        if (isAdditionalSheet)
        {
            ws.Cell(1, 1).Value = "Note: ALL ITEMS NOT IN THE TEMPLATE REQUIRE MARKET SCOPING!";
            ws.Cell(1, 1).Style.Font.Bold = true;
            ws.Cell(1, 1).Style.Font.FontColor = XLColor.DarkRed;
        }

        // Agency Title Banner
        WriteCenteredTitleRow(ws, 2, 1, lastCol - 2, "Republic of the Philippines", 10, bold: false);
        WriteCenteredTitleRow(ws, 3, 1, lastCol - 2, "Department of Health", 10, bold: false);
        WriteCenteredTitleRow(ws, 4, 1, lastCol - 2, "DAVAO REGIONAL MEDICAL CENTER", 12, bold: true);

        var ppmpNo = string.IsNullOrWhiteSpace(ppmp.PPMPNumber) ? ppmp.PPMPReference : ppmp.PPMPNumber;
        WriteCenteredTitleRow(ws, 5, 1, lastCol - 2, $"PROJECT PROCUREMENT MANAGEMENT PLAN (PPMP) NO. {ppmpNo}", 11, bold: true);

        var addendumMark = ppmp.IsAddendum ? "[✔] Addendum" : "[ ] Addendum";
        var indicativeMark = string.Equals(ppmp.PlanType, "Indicative", StringComparison.OrdinalIgnoreCase)
            ? "[✔] INDICATIVE"
            : "[ ] INDICATIVE";
        var finalMark = string.Equals(ppmp.PlanType, "Final", StringComparison.OrdinalIgnoreCase)
            ? "[✔] FINAL"
            : "[ ] FINAL";
        WriteCenteredTitleRow(ws, 6, 1, lastCol - 2, $"{addendumMark}    {indicativeMark}    {finalMark}    ({ppmp.PPMPType})", 10, bold: true);

        // Metadata
        ws.Cell(8, 1).Value = $"Fiscal Year: {ppmp.PlanningYear}";
        ws.Cell(8, 1).Style.Font.Bold = true;
        ws.Cell(9, 1).Value = $"End-User or Implementing Unit: {ppmp.EndUserUnitName}";
        ws.Cell(9, 1).Style.Font.Bold = true;
        ws.Cell(9, sourceCol).Value = $"Category: {categoryLabel}";
        ws.Cell(9, sourceCol).Style.Font.Bold = true;

        // Group Headers (Row 11)
        ws.Range(11, 1, 11, modeCol - 1).Merge().Value = "PROCUREMENT PROJECT DETAILS";
        ws.Range(11, modeCol, 11, preProcCol).Merge().Value = "PROCUREMENT MODE";
        ws.Range(11, startCol, 11, deliveryCol).Merge().Value = "PROJECTED TIMELINE (MM/YYYY)";
        ws.Range(11, sourceCol, 11, budgetCol).Merge().Value = "FUNDING DETAILS";
        ws.Cell(11, docsCol).Value = "ATTACHED SUPPORTING DOCUMENTS";
        ws.Cell(11, remarksCol).Value = "REMARKS";
        ApplyHeaderBandStyle(ws.Range(11, 1, 11, lastCol), XLColor.FromHtml("#064E3B"), XLColor.White);

        // Main Column Headers (Row 12)
        ws.Cell(12, 1).Value = "General Description and Objective of the Project to be Procured";
        ws.Cell(12, 2).Value = "Type of the Project (Goods, Infrastructure, Consulting Services)";
        ws.Range(12, qtyCol, 12, unitPriceCol).Merge().Value = "Quantity and Size of the Project to be Procured";
        ws.Cell(12, modeCol).Value = "Recommended Mode of Procurement";
        ws.Cell(12, preProcCol).Value = "Pre-Procurement Conference (Yes/No)";
        ws.Cell(12, startCol).Value = "Start of Procurement Activity";
        ws.Cell(12, endCol).Value = "End of Procurement Activity";
        ws.Cell(12, deliveryCol).Value = "Expected Delivery / Implementation Period";
        ws.Cell(12, sourceCol).Value = "Source of Funds";
        ws.Cell(12, budgetCol).Value = "Estimated Budget / Authorized Budgetary Allocation (PhP)";
        ws.Cell(12, docsCol).Value = "Attached Supporting Documents";
        ws.Cell(12, remarksCol).Value = "Remarks";
        ApplyHeaderBandStyle(ws.Range(12, 1, 12, lastCol), XLColor.FromHtml("#047857"), XLColor.White);

        // Sub-headers (Row 13)
        ws.Cell(13, 1).Value = "Column 1";
        ws.Cell(13, 2).Value = "Column 2";
        ws.Cell(13, qtyCol).Value = "Quantity";
        for (var t = 0; t < teamColumns.Count; t++)
        {
            ws.Cell(13, qtyCol + 1 + t).Value = teamColumns[t];
        }
        ws.Cell(13, unitCol).Value = "Unit of Issue";
        ws.Cell(13, unitPriceCol).Value = "ABC/unit";
        ws.Cell(13, modeCol).Value = "Column 4";
        ws.Cell(13, preProcCol).Value = "Column 5";
        ws.Cell(13, startCol).Value = "Column 6";
        ws.Cell(13, endCol).Value = "Column 7";
        ws.Cell(13, deliveryCol).Value = "Column 8";
        ws.Cell(13, sourceCol).Value = "Column 9";
        ws.Cell(13, budgetCol).Value = "Column 10";
        ws.Cell(13, docsCol).Value = "Column 11";
        ws.Cell(13, remarksCol).Value = "Column 12";
        ApplyHeaderBandStyle(ws.Range(13, 1, 13, lastCol), XLColor.FromHtml("#ECFDF5"), XLColor.FromHtml("#064E3B"));

        // Data Rows
        const int firstDataRow = 14;
        var row = firstDataRow;
        foreach (var item in items)
        {
            var description = string.IsNullOrWhiteSpace(item.GeneralDescriptionAndObjective)
                ? item.ItemDescription
                : item.GeneralDescriptionAndObjective;

            ws.Cell(row, 1).Value = description;
            ws.Cell(row, 2).Value = item.ProjectType;
            ws.Cell(row, qtyCol).Value = item.Quantity;
            ws.Cell(row, qtyCol).Style.NumberFormat.Format = "#,##0.##";

            for (var t = 0; t < teamColumns.Count; t++)
            {
                var teamCode = teamColumns[t];
                var allocQty = item.TeamAllocations
                    .Where(a => string.Equals(
                        string.IsNullOrWhiteSpace(a.TeamCode) ? a.TeamName : a.TeamCode,
                        teamCode,
                        StringComparison.OrdinalIgnoreCase))
                    .Sum(a => a.Quantity);
                if (allocQty > 0)
                {
                    ws.Cell(row, qtyCol + 1 + t).Value = allocQty;
                    ws.Cell(row, qtyCol + 1 + t).Style.NumberFormat.Format = "#,##0.##";
                }
            }

            ws.Cell(row, unitCol).Value = item.Unit;
            ws.Cell(row, unitPriceCol).Value = item.UnitPrice;
            ws.Cell(row, unitPriceCol).Style.NumberFormat.Format = "#,##0.00";
            ws.Cell(row, modeCol).Value = item.RecommendedModeOfProcurement;
            ws.Cell(row, preProcCol).Value = item.PreProcurementConference ? "YES" : "NO";
            ws.Cell(row, startCol).Value = item.StartOfProcurementActivity;
            ws.Cell(row, endCol).Value = item.EndOfProcurementActivity;
            ws.Cell(row, deliveryCol).Value = item.ExpectedDeliveryImplementationPeriod;
            ws.Cell(row, sourceCol).Value = item.SourceOfFunds;

            var qtyAddr = ws.Cell(row, qtyCol).Address.ToStringRelative();
            var priceAddr = ws.Cell(row, unitPriceCol).Address.ToStringRelative();
            ws.Cell(row, budgetCol).FormulaA1 = $"={qtyAddr}*{priceAddr}";
            ws.Cell(row, budgetCol).Style.NumberFormat.Format = "#,##0.00";

            ws.Cell(row, docsCol).Value = item.AttachedSupportingDocuments;
            ws.Cell(row, remarksCol).Value = string.IsNullOrWhiteSpace(item.Specifications)
                ? categoryLabel
                : $"{categoryLabel} | {item.Specifications}";

            var dataRange = ws.Range(row, 1, row, lastCol);
            dataRange.Style.Alignment.WrapText = true;
            dataRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
            dataRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            dataRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            row++;
        }

        // Total Row
        var totalRow = row;
        ws.Cell(totalRow, sourceCol).Value = "TOTAL BUDGET:";
        ws.Cell(totalRow, sourceCol).Style.Font.Bold = true;
        ws.Cell(totalRow, sourceCol).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        if (items.Count > 0)
        {
            ws.Cell(totalRow, budgetCol).FormulaA1 =
                $"=SUM({ws.Cell(firstDataRow, budgetCol).Address.ToStringRelative()}:{ws.Cell(totalRow - 1, budgetCol).Address.ToStringRelative()})";
        }
        else
        {
            ws.Cell(totalRow, budgetCol).Value = 0m;
        }
        ws.Cell(totalRow, budgetCol).Style.NumberFormat.Format = "#,##0.00";
        ws.Cell(totalRow, budgetCol).Style.Font.Bold = true;
        ws.Range(totalRow, 1, totalRow, lastCol).Style.Fill.BackgroundColor = XLColor.FromHtml("#F1F5F9");

        // Signatories
        var sigRow = totalRow + 2;
        ws.Cell(sigRow, 1).Value = "Prepared by:";
        ws.Cell(sigRow, modeCol).Value = "Submitted by:";
        ws.Cell(sigRow, 1).Style.Font.Bold = true;
        ws.Cell(sigRow, modeCol).Style.Font.Bold = true;

        ws.Cell(sigRow + 2, 1).Value = ppmp.CreatedByName;
        ws.Cell(sigRow + 2, 1).Style.Font.Bold = true;
        ws.Cell(sigRow + 3, 1).Value = string.IsNullOrWhiteSpace(ppmp.CreatedByPosition) ? "[End-User or Implementing Unit]" : ppmp.CreatedByPosition;
        ws.Cell(sigRow + 4, 1).Value = ppmp.EndUserUnitName;
        ws.Cell(sigRow + 5, 1).Value = $"Date: {(ppmp.SubmittedAt?.ToString("yyyy-MM-dd") ?? "_____________")}";

        ws.Cell(sigRow + 2, modeCol).Value = string.IsNullOrWhiteSpace(unitHead?.UnitHeadName)
            ? "____________________________"
            : unitHead.UnitHeadName;
        ws.Cell(sigRow + 2, modeCol).Style.Font.Bold = true;
        ws.Cell(sigRow + 3, modeCol).Value = string.IsNullOrWhiteSpace(unitHead?.UnitHeadPosition)
            ? "[Head of the End-User or Implementing Unit]"
            : unitHead.UnitHeadPosition;
        ws.Cell(sigRow + 4, modeCol).Value = ppmp.EndUserUnitName;
        ws.Cell(sigRow + 5, modeCol).Value = "Date: _____________";

        ConfigureSheetLayout(ws, lastCol, firstColWidth: 42);
    }

    private static void WriteAPPOfficialSheet(
        XLWorkbook workbook,
        APPDetailDto app,
        APPExportContext context)
    {
        var ws = workbook.Worksheets.Add("APP HOP-QR-PRO-002");
        const int lastCol = 15;

        // Top Reference Box (HOP-QR-PRO-002)
        ws.Cell(1, 14).Value = "Reference Code:";
        ws.Cell(1, 15).Value = "HOP-QR-PRO-002";
        ws.Cell(2, 14).Value = "Revision No.:";
        ws.Cell(2, 15).Value = Math.Max(0, app.RevisionNo - 1);
        ws.Cell(3, 14).Value = "Effective Date:";
        ws.Cell(3, 15).Value = "January 1, 2026";
        ws.Range(1, 14, 3, 15).Style.Font.FontSize = 9;
        ws.Range(1, 14, 3, 14).Style.Font.Bold = true;

        WriteCenteredTitleRow(ws, 2, 1, 13, "Republic of the Philippines", 10, bold: false);
        WriteCenteredTitleRow(ws, 3, 1, 13, "Department of Health", 10, bold: false);
        WriteCenteredTitleRow(ws, 4, 1, 13, "DAVAO REGIONAL MEDICAL CENTER", 12, bold: true);
        WriteCenteredTitleRow(ws, 5, 1, 13, $"ANNUAL PROCUREMENT PLAN FOR FY {context.PlanningYear}", 12, bold: true);
        WriteCenteredTitleRow(ws, 6, 1, 13, $"As of {DateTime.UtcNow:MMMM dd, yyyy} · Reference: {app.APPReference}", 9, bold: false);

        var ind = string.Equals(app.APPType, "Indicative", StringComparison.OrdinalIgnoreCase) ? "[✔] INDICATIVE" : "[ ] INDICATIVE";
        var fin = string.Equals(app.APPType, "Final", StringComparison.OrdinalIgnoreCase) ? "[✔] FINAL" : "[ ] FINAL";
        var upd = string.Equals(app.APPType, "Updated", StringComparison.OrdinalIgnoreCase) || app.RevisionNo > 1
            ? $"[✔] UPDATED Version No. {app.RevisionNo}"
            : "[ ] UPDATED Version No. ___";
        WriteCenteredTitleRow(ws, 7, 1, 13, $"{ind}        {fin}        {upd}", 10, bold: true);

        // Group Headers (Row 9)
        ws.Range(9, 1, 9, 9).Merge().Value = "PROCUREMENT PROJECT DETAILS";
        ws.Range(9, 10, 9, 11).Merge().Value = "PROJECTED TIMELINE (MM/YYYY)";
        ws.Range(9, 12, 9, 13).Merge().Value = "FUNDING DETAILS";
        ws.Cell(9, 14).Value = "PROCUREMENT STRATEGY OR TOOLS";
        ws.Cell(9, 15).Value = "REMARKS";
        ApplyHeaderBandStyle(ws.Range(9, 1, 9, lastCol), XLColor.FromHtml("#064E3B"), XLColor.White);

        // Column Headers (Row 10)
        var headers = new[]
        {
            "PAP Code",
            "Object Code (UACS)",
            "Project Title",
            "End-User or Implementing Unit",
            "Classification (Goods, Infrastructure, Consulting)",
            "General Description of the Procurement Project",
            "Mode of Procurement",
            "To be covered by an Early Procurement Activity? (Yes/No)",
            "Criteria for Bid Evaluation",
            "Start of Procurement Activity",
            "End of Procurement Activity",
            "Source of Fund",
            "Estimated Budget / Approved Budget for the Contract (PhP)",
            "Procurement Strategy or Tools",
            "Remarks"
        };
        for (var col = 1; col <= headers.Length; col++)
        {
            ws.Cell(10, col).Value = headers[col - 1];
        }
        ApplyHeaderBandStyle(ws.Range(10, 1, 10, lastCol), XLColor.FromHtml("#047857"), XLColor.White);

        var allItems = app.Categories
            .SelectMany(c => c.Items.Select(i => new
            {
                CategoryName = context.CategoryNames.GetValueOrDefault(c.CategoryId, $"Category {c.CategoryId}"),
                Item = i
            }))
            .ToList();

        var regularItems = allItems.Where(x => !x.Item.IsPSDBMCSE).ToList();
        var cseItems = allItems.Where(x => x.Item.IsPSDBMCSE).ToList();

        var row = 11;
        row = WriteSectionBanner(ws, row, lastCol, "Early and Regular Procurement Activities");
        var firstBudgetRow = row;
        foreach (var entry in regularItems)
        {
            WriteAPPOfficialRow(ws, row, entry.Item, entry.CategoryName);
            row++;
        }

        if (cseItems.Count > 0)
        {
            row = WriteSectionBanner(ws, row, lastCol, "Common Use Supplies and Equipment (CSE) to be purchased from PS-DBM");
            foreach (var entry in cseItems)
            {
                WriteAPPOfficialRow(ws, row, entry.Item, entry.CategoryName);
                row++;
            }
        }

        // Totals Block
        var totalRow = row;
        ws.Cell(totalRow, 12).Value = "TOTAL";
        ws.Cell(totalRow, 12).Style.Font.Bold = true;
        ws.Cell(totalRow, 13).Value = app.TotalEstimatedBudget;
        ws.Cell(totalRow, 13).Style.NumberFormat.Format = "#,##0.00";
        ws.Cell(totalRow, 13).Style.Font.Bold = true;
        ws.Range(totalRow, 1, totalRow, lastCol).Style.Fill.BackgroundColor = XLColor.FromHtml("#F1F5F9");

        var summaryStart = totalRow + 2;
        ws.Cell(summaryStart, 10).Value = "Total Amount of Estimated Budget for EPA Projects:";
        ws.Cell(summaryStart, 13).Value = app.TotalEPABudget;
        ws.Cell(summaryStart + 1, 10).Value = "Total Amount of CSEs to be purchased from PS-DBM:";
        ws.Cell(summaryStart + 1, 13).Value = app.TotalPSDBMCSEBudget;
        ws.Cell(summaryStart + 2, 10).Value = "Total Amount of Estimated Budget:";
        ws.Cell(summaryStart + 2, 13).Value = app.TotalEstimatedBudget;
        ws.Range(summaryStart, 10, summaryStart + 2, 13).Style.Font.Bold = true;
        ws.Range(summaryStart, 13, summaryStart + 2, 13).Style.NumberFormat.Format = "#,##0.00";

        // Signatories (Prepared by BAC Secretariat, Recommended by CAO, Recommended by BAC Chair, Approved by MCC II)
        var sigRow = summaryStart + 4;
        WriteAPPSignatoryBlock(ws, sigRow, 3, "Prepared by:", app.PreparedByName, app.PreparedByPosition ?? "Supervising Administrative Officer", "Bids and Awards Committee Secretariat", app.PreparedAt);
        WriteAPPSignatoryBlock(ws, sigRow, 6, "Recommended by:", app.CAORecommendedByName, app.CAORecommendedByPosition ?? "Chief Administrative Officer", "Chief Administrative Officer", app.CAORecommendedAt);
        WriteAPPSignatoryBlock(ws, sigRow, 9, "Recommended by:", app.RecommendedByName, app.RecommendedByPosition ?? "BAC Chairperson", "Bids and Awards Committee Chairperson", app.RecommendedAt);
        WriteAPPSignatoryBlock(ws, sigRow, 12, "Approved by:", app.ApprovedByName, app.ApprovedByPosition ?? "Medical Center Chief II", "Head of Procuring Entity", app.ApprovedAt);

        ConfigureSheetLayout(ws, lastCol, firstColWidth: 16);
        ws.Column(3).Width = 34;
        ws.Column(6).Width = 38;
        _ = firstBudgetRow;
    }

    private void WriteAPPNgpa24ColSheets(
        XLWorkbook workbook,
        APPDetailDto app,
        APPExportContext context)
    {
        var ws = workbook.Worksheets.Add("APP");
        const int lastCol = 24;

        var title = string.Equals(app.APPType, "Indicative", StringComparison.OrdinalIgnoreCase)
            ? $"INDICATIVE ANNUAL PROCUREMENT PLAN FOR FY {context.PlanningYear}"
            : string.Equals(app.APPType, "Updated", StringComparison.OrdinalIgnoreCase) || app.RevisionNo > 1
                ? $"UPDATED ANNUAL PROCUREMENT PLAN FOR FY {context.PlanningYear} (Version {app.RevisionNo})"
                : $"FINAL ANNUAL PROCUREMENT PLAN FOR FY {context.PlanningYear}";

        ws.Cell(1, 1).Value = title;
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 13;

        var metaRows = new (string Label, object Value)[]
        {
            ("Name of Agency / Procuring Entity:", _agency.Name),
            ("Complete Address:", _agency.CompleteAddress),
            ("Contact Person:", _agency.ContactPerson),
            ("Contact Number:", _agency.ContactNumber),
            ("Agency Email Address:", _agency.EmailAddress),
            ("Agency Classification:", _agency.Classification),
            ("Total Amount of ABC in the APP:", app.TotalEstimatedBudget),
            ("Total Amount of projects under Competitive Bidding:", app.TotalCompetitiveBiddingBudget),
            ("Total Amount of projects under Alternative Modes:", app.TotalAlternativeModesBudget),
            ("Total Amount of ABC for EPA Projects:", app.TotalEPABudget),
            ("APP Revision No.:", app.RevisionNo)
        };

        for (var i = 0; i < metaRows.Length; i++)
        {
            var r = i + 2;
            ws.Cell(r, 1).Value = metaRows[i].Label;
            ws.Cell(r, 1).Style.Font.Bold = true;
            var valCell = ws.Cell(r, 4);
            if (metaRows[i].Value is decimal dec)
            {
                valCell.Value = dec;
                valCell.Style.NumberFormat.Format = "#,##0.00";
            }
            else if (metaRows[i].Value is int num)
            {
                valCell.Value = num;
            }
            else
            {
                valCell.Value = metaRows[i].Value?.ToString() ?? "";
            }
        }

        const int headerRow = 14;
        const int subHeaderRow = 15;
        var colHeaders = new[]
        {
            "Code (PAP)",
            "Object Code (UACS)",
            "Name of Procurement Project with General Description",
            "Classification",
            "End-User or Implementing Unit",
            "Mode of Procurement",
            "Criteria for Bid Evaluation",
            "Marginalized Sector (Y/N)",
            "Green Technical Specifications (Y/N)",
            "Target Date of PR Submission",
            "Schedule of Each Procurement Activity",
            "",
            "Source of Funds",
            "Approved Budget for the Contract (PhP)",
            "",
            "",
            "Total Project Cost (MYCA)",
            "Life Cycle Cost / TCO",
            "Procurement Strategy or Tools",
            "List of Prospective Bidders",
            "List of Potential Observers",
            "Identified Procurement Agent",
            "Collaborating Procuring Entities",
            "Remarks"
        };

        for (var c = 1; c <= lastCol; c++)
        {
            ws.Cell(headerRow, c).Value = colHeaders[c - 1];
        }
        ws.Range(headerRow, 11, headerRow, 12).Merge();
        ws.Range(headerRow, 14, headerRow, 16).Merge();

        ws.Cell(subHeaderRow, 11).Value = "Advertisement / IB / REI / RFP / RFQ";
        ws.Cell(subHeaderRow, 12).Value = "Issuance of Notice of Award";
        ws.Cell(subHeaderRow, 14).Value = "Total";
        ws.Cell(subHeaderRow, 15).Value = "MOOE";
        ws.Cell(subHeaderRow, 16).Value = "CO";

        ApplyHeaderBandStyle(ws.Range(headerRow, 1, subHeaderRow, lastCol), XLColor.FromHtml("#064E3B"), XLColor.White);

        var allItems = app.Categories
            .SelectMany(c => c.Items.Select(i => new
            {
                CategoryName = context.CategoryNames.GetValueOrDefault(c.CategoryId, $"Category {c.CategoryId}"),
                Item = i
            }))
            .ToList();

        var row = 16;
        row = WriteSectionBanner(ws, row, lastCol, "Early and Regular Procurement Activities");
        foreach (var entry in allItems.Where(x => !x.Item.IsPSDBMCSE))
        {
            WriteAPPNgpaRow(ws, row, entry.Item, entry.CategoryName);
            row++;
        }

        var cseItems = allItems.Where(x => x.Item.IsPSDBMCSE).ToList();
        if (cseItems.Count > 0)
        {
            row = WriteSectionBanner(ws, row, lastCol, "Common Use Supplies and Equipment (CSE) to be purchased from PS-DBM");
            foreach (var entry in cseItems)
            {
                WriteAPPNgpaRow(ws, row, entry.Item, entry.CategoryName);
                row++;
            }
        }

        // Totals Row
        ws.Cell(row, 13).Value = "TOTAL";
        ws.Cell(row, 13).Style.Font.Bold = true;
        ws.Cell(row, 14).Value = app.TotalEstimatedBudget;
        ws.Cell(row, 15).Value = app.TotalMOOE;
        ws.Cell(row, 16).Value = app.TotalCapitalOutlay;
        ws.Range(row, 14, row, 16).Style.NumberFormat.Format = "#,##0.00";
        ws.Range(row, 1, row, lastCol).Style.Font.Bold = true;
        ws.Range(row, 1, row, lastCol).Style.Fill.BackgroundColor = XLColor.FromHtml("#F1F5F9");

        var sigRow = row + 2;
        WriteAPPSignatoryBlock(ws, sigRow, 3, "Prepared by:", app.PreparedByName, app.PreparedByPosition ?? "Supervising Administrative Officer", "Bids and Awards Committee Secretariat", app.PreparedAt);
        WriteAPPSignatoryBlock(ws, sigRow, 7, "Recommended by:", app.CAORecommendedByName, app.CAORecommendedByPosition ?? "Chief Administrative Officer", "Chief Administrative Officer", app.CAORecommendedAt);
        WriteAPPSignatoryBlock(ws, sigRow, 11, "Recommended by:", app.RecommendedByName, app.RecommendedByPosition ?? "BAC Chairperson", "Bids and Awards Committee Chairperson", app.RecommendedAt);
        WriteAPPSignatoryBlock(ws, sigRow, 15, "Approved by:", app.ApprovedByName, app.ApprovedByPosition ?? "Medical Center Chief II", "Head of Procuring Entity", app.ApprovedAt);

        ConfigureSheetLayout(ws, lastCol, firstColWidth: 18);
        ws.Column(3).Width = 40;

        WriteAPPDataSummarySheet(workbook.Worksheets.Add("APP Data Summary"), app, allItems.Select(x => (x.Item, x.CategoryName)).ToList());
    }

    private static void WriteAPPDataSummarySheet(
        IXLWorksheet ws,
        APPDetailDto app,
        IReadOnlyList<(APPItemDto Item, string CategoryName)> items)
    {
        ws.Cell(1, 1).Value = "APP DATA SUMMARY";
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 13;
        ws.Cell(2, 1).Value = $"As of {DateTime.UtcNow:yyyy-MM-dd} · {app.APPReference}";

        ws.Cell(4, 1).Value = "Total Amount of Planned Procurement Activities:";
        ws.Cell(4, 2).Value = app.TotalEstimatedBudget;
        ws.Cell(4, 2).Style.NumberFormat.Format = "#,##0.00";
        ws.Cell(4, 4).Value = "Total No. of Planned Procurement Activities:";
        ws.Cell(4, 5).Value = items.Count;
        ws.Range(4, 1, 4, 5).Style.Font.Bold = true;

        ws.Cell(6, 1).Value = "Breakdown by Classification";
        ws.Cell(6, 2).Value = "Count";
        ws.Cell(6, 3).Value = "Estimated Budget (PhP)";
        ws.Cell(6, 4).Value = "Life Cycle Cost (PhP)";
        ApplyHeaderBandStyle(ws.Range(6, 1, 6, 4), XLColor.FromHtml("#064E3B"), XLColor.White);

        var row = 7;
        foreach (var group in items.GroupBy(x => NormalizeClassification(x.Item.Classification, x.CategoryName)).OrderBy(g => g.Key))
        {
            ws.Cell(row, 1).Value = group.Key;
            ws.Cell(row, 2).Value = group.Count();
            ws.Cell(row, 3).Value = group.Sum(x => x.Item.EstimatedBudget);
            ws.Cell(row, 4).Value = group.Sum(x => x.Item.LifeCycleCost ?? 0m);
            ws.Range(row, 3, row, 4).Style.NumberFormat.Format = "#,##0.00";
            row++;
        }

        row += 1;
        ws.Cell(row, 1).Value = "Breakdown by Mode of Procurement";
        ws.Cell(row, 2).Value = "Count";
        ws.Cell(row, 3).Value = "Estimated Budget (PhP)";
        ws.Cell(row, 4).Value = "Life Cycle Cost (PhP)";
        ApplyHeaderBandStyle(ws.Range(row, 1, row, 4), XLColor.FromHtml("#047857"), XLColor.White);
        row++;

        foreach (var group in items.GroupBy(x => string.IsNullOrWhiteSpace(x.Item.ModeOfProcurement) ? "Unspecified" : x.Item.ModeOfProcurement).OrderBy(g => g.Key))
        {
            ws.Cell(row, 1).Value = group.Key;
            ws.Cell(row, 2).Value = group.Count();
            ws.Cell(row, 3).Value = group.Sum(x => x.Item.EstimatedBudget);
            ws.Cell(row, 4).Value = group.Sum(x => x.Item.LifeCycleCost ?? 0m);
            ws.Range(row, 3, row, 4).Style.NumberFormat.Format = "#,##0.00";
            row++;
        }

        ws.Columns(1, 5).AdjustToContents();
    }

    private static void WriteAPPOfficialRow(
        IXLWorksheet ws,
        int row,
        APPItemDto item,
        string categoryName)
    {
        ws.Cell(row, 1).Value = item.PAPCode ?? item.ItemCode;
        ws.Cell(row, 2).Value = item.ObjectCode ?? "";
        ws.Cell(row, 3).Value = item.ProcurementProjectName ?? item.ItemDescription;
        ws.Cell(row, 4).Value = item.EndUser ?? "";
        ws.Cell(row, 5).Value = NormalizeClassification(item.Classification, categoryName);
        ws.Cell(row, 6).Value = item.GeneralDescription ?? item.ItemDescription;
        ws.Cell(row, 7).Value = item.ModeOfProcurement ?? "";
        ws.Cell(row, 8).Value = item.IsEarlyProcurementActivity ? "Yes" : "No";
        ws.Cell(row, 9).Value = item.BidEvaluationCriteria ?? "";
        ws.Cell(row, 10).Value = item.StartOfProcurementActivity ?? "";
        ws.Cell(row, 11).Value = item.EndOfProcurementActivity ?? "";
        ws.Cell(row, 12).Value = item.SourceOfFunds ?? "";
        ws.Cell(row, 13).Value = item.EstimatedBudget;
        ws.Cell(row, 13).Style.NumberFormat.Format = "#,##0.00";
        ws.Cell(row, 14).Value = item.ProcurementStrategyTools ?? "";
        ws.Cell(row, 15).Value = item.Remarks ?? "";

        ApplyAppRowStyling(ws.Range(row, 1, row, 15), item.IsUpdatedInRevision);
    }

    private static void WriteAPPNgpaRow(
        IXLWorksheet ws,
        int row,
        APPItemDto item,
        string categoryName)
    {
        ws.Cell(row, 1).Value = item.PAPCode ?? item.ItemCode;
        ws.Cell(row, 2).Value = item.ObjectCode ?? "";
        ws.Cell(row, 3).Value = $"{item.ProcurementProjectName ?? item.ItemDescription}{(string.IsNullOrWhiteSpace(item.GeneralDescription) ? "" : $"\n{item.GeneralDescription}")}";
        ws.Cell(row, 4).Value = NormalizeClassification(item.Classification, categoryName);
        ws.Cell(row, 5).Value = item.EndUser ?? "";
        ws.Cell(row, 6).Value = item.ModeOfProcurement ?? "";
        ws.Cell(row, 7).Value = item.BidEvaluationCriteria ?? "";
        ws.Cell(row, 8).Value = FormatNullableYesNo(item.MarginalizedSectorConsideration);
        ws.Cell(row, 9).Value = FormatNullableYesNo(item.GreenTechnicalSpecifications);
        ws.Cell(row, 10).Value = item.TargetPRSubmissionDate ?? "";
        ws.Cell(row, 11).Value = item.StartOfProcurementActivity ?? "";
        ws.Cell(row, 12).Value = item.EndOfProcurementActivity ?? "";
        ws.Cell(row, 13).Value = item.SourceOfFunds ?? "";
        ws.Cell(row, 14).Value = item.EstimatedBudget;
        ws.Cell(row, 15).Value = item.MOOE ?? 0m;
        ws.Cell(row, 16).Value = item.CapitalOutlay ?? 0m;
        ws.Cell(row, 17).Value = item.MultiYearContractCost ?? 0m;
        ws.Cell(row, 18).Value = item.LifeCycleCost ?? 0m;
        ws.Range(row, 14, row, 18).Style.NumberFormat.Format = "#,##0.00";
        ws.Cell(row, 19).Value = item.ProcurementStrategyTools ?? "";
        ws.Cell(row, 20).Value = item.ProspectiveBidders ?? "";
        ws.Cell(row, 21).Value = item.PotentialObservers ?? "";
        ws.Cell(row, 22).Value = item.ProcurementAgent ?? "";
        ws.Cell(row, 23).Value = item.CollaboratingEntities ?? "";
        ws.Cell(row, 24).Value = item.Remarks ?? "";

        ApplyAppRowStyling(ws.Range(row, 1, row, 24), item.IsUpdatedInRevision);
    }

    private static void ApplyAppRowStyling(IXLRange range, bool isUpdatedInRevision)
    {
        range.Style.Alignment.WrapText = true;
        range.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
        range.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        range.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        if (isUpdatedInRevision)
        {
            range.Style.Font.Bold = true;
            range.Style.Fill.BackgroundColor = XLColor.FromHtml("#FEF3C7");
        }
    }

    private static int WriteSectionBanner(IXLWorksheet ws, int row, int lastCol, string title)
    {
        var banner = ws.Range(row, 1, row, lastCol);
        banner.Merge().Value = title;
        banner.Style.Font.Bold = true;
        banner.Style.Fill.BackgroundColor = XLColor.FromHtml("#E2E8F0");
        banner.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        return row + 1;
    }

    private static void WriteAPPSignatoryBlock(
        IXLWorksheet ws,
        int startRow,
        int col,
        string label,
        string? name,
        string position,
        string officeRole,
        DateTime? actedAt)
    {
        ws.Cell(startRow, col).Value = label;
        ws.Cell(startRow, col).Style.Font.Bold = true;
        ws.Cell(startRow + 2, col).Value = string.IsNullOrWhiteSpace(name) ? "__________________________" : name;
        ws.Cell(startRow + 2, col).Style.Font.Bold = true;
        ws.Cell(startRow + 3, col).Value = position;
        ws.Cell(startRow + 4, col).Value = officeRole;
        ws.Cell(startRow + 5, col).Value = $"Date: {(actedAt?.ToString("yyyy-MM-dd") ?? "_____________")}";
    }

    private static void WriteCenteredTitleRow(
        IXLWorksheet ws,
        int row,
        int startCol,
        int endCol,
        string text,
        double fontSize,
        bool bold)
    {
        var range = ws.Range(row, startCol, row, endCol);
        range.Merge().Value = text;
        range.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        range.Style.Font.FontSize = fontSize;
        range.Style.Font.Bold = bold;
    }

    private static void ApplyHeaderBandStyle(IXLRange range, XLColor bg, XLColor fg)
    {
        range.Style.Fill.BackgroundColor = bg;
        range.Style.Font.FontColor = fg;
        range.Style.Font.Bold = true;
        range.Style.Font.FontSize = 9;
        range.Style.Alignment.WrapText = true;
        range.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        range.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        range.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        range.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
    }

    private static void ConfigureSheetLayout(IXLWorksheet ws, int lastCol, double firstColWidth)
    {
        ws.Column(1).Width = firstColWidth;
        for (var col = 2; col <= lastCol; col++)
        {
            ws.Column(col).Width = 18;
        }
        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        ws.PageSetup.FitToPages(1, 0);
    }

    private static string NormalizeClassification(string? classification, string categoryName)
    {
        if (!string.IsNullOrWhiteSpace(classification))
        {
            return classification;
        }

        return categoryName.Contains("Service", StringComparison.OrdinalIgnoreCase)
            ? "Goods"
            : "Goods";
    }

    private static string FormatNullableYesNo(bool? value) =>
        value.HasValue ? (value.Value ? "Y" : "N") : "N";

    private static string CreateUniqueSheetName(string rawName, ISet<string> usedNames)
    {
        var invalidChars = new[] { '[', ']', ':', '*', '?', '/', '\\' };
        var cleaned = new string(rawName.Select(ch => invalidChars.Contains(ch) ? ' ' : ch).ToArray()).Trim();
        if (string.IsNullOrWhiteSpace(cleaned))
        {
            cleaned = "Sheet";
        }

        var baseName = cleaned.Length > 31 ? cleaned[..31].Trim() : cleaned;
        var candidate = baseName;
        var suffix = 2;
        while (!usedNames.Add(candidate))
        {
            var tag = $" ({suffix++})";
            var maxLen = Math.Max(1, 31 - tag.Length);
            candidate = $"{baseName[..Math.Min(baseName.Length, maxLen)]}{tag}";
        }

        return candidate;
    }

    private static byte[] SaveWorkbookToBytes(XLWorkbook workbook)
    {
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }
}
