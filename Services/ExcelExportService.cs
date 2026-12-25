using ClosedXML.Excel;
using EmployeeManagementApp.Models;
using EmployeeManagementApp.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
namespace EmployeeManagementApp.Services
{
    public class OvertimeExcelService : IOvertimeExcelService
    {
        private static readonly string LOGO_PATH = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "OSI_logo.png");
        private static readonly string MANAGER_SIGN_PATH = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "Sign_BobyGunarso.png");
        private static readonly string OM_SIGN_PATH = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "Sign_Bernardino.png");
        private static readonly string[] OT_CLASSIFICATION_NOTES = {
            "Rework", "Material Late", "Additional Project", "FA Run", "QA Support",
            "Eng. Support", "Repair and Maintenance", "Store / Planning Support",
            "Testing / Debugging", "Reporting / admin", "Others (please specify)"
        };
        public byte[] GenerateOvertimeSummaryExcel(IEnumerable<OvertimeRequest> requests)
        {
            var groupedRequests = requests
                .GroupBy(r => new { r.Employee.Department, r.OvertimeDate.Date })
                .Select(g => new GroupedOvertimeRequest
                {
                    Department = g.Key.Department,
                    OvertimeDate = g.Key.Date,
                    Requests = g.ToList()
                })
                .ToLookup(g => g.Department);
            using (var workbook = new XLWorkbook())
            {
                foreach (var departmentGroup in groupedRequests)
                {
                    foreach (var dateGroup in departmentGroup)
                    {
                        var firstRequest = dateGroup.Requests.First();
                        var sheetName = $"{firstRequest.Employee.Department.Replace("/", "-")}_{dateGroup.OvertimeDate:ddMMyy}";
                        var worksheet = workbook.Worksheets.Add(sheetName.Length > 31 ? sheetName.Substring(0, 31) : sheetName);
                        SetupPage(worksheet);
                        CreateHeader(worksheet, dateGroup.OvertimeDate, departmentGroup.Key, firstRequest.Shift);
                        int currentRow = CreateContentTable(worksheet, dateGroup.Requests);
                        CreateCombinedFooterAndNotes(worksheet, currentRow + 2, firstRequest);
                        SetColumnWidths(worksheet);
                    }
                }
                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    return stream.ToArray();
                }
            }
        }
        private void SetupPage(IXLWorksheet worksheet)
        {
            worksheet.PageSetup.PageOrientation = XLPageOrientation.Landscape;
            worksheet.PageSetup.PaperSize = XLPaperSize.A4Paper;
            worksheet.PageSetup.Margins.Top = 0.5;
            worksheet.PageSetup.Margins.Bottom = 0.75; 
            worksheet.PageSetup.Margins.Left = 0.5;
            worksheet.PageSetup.Margins.Right = 0.5;
            worksheet.PageSetup.Footer.Left.AddText("F-03-08 Rev A").SetFontSize(8);
            worksheet.PageSetup.Footer.Right.AddText("Effective date: 4 Jun 10").SetFontSize(8);
        }
        private void SetColumnWidths(IXLWorksheet worksheet)
        {
            worksheet.Column(1).Width = 3.5;   
            worksheet.Column(2).Width = 10;                worksheet.Column(3).Width = 20;                worksheet.Column(4).Width = 15;                worksheet.Column(5).Width = 7;                 worksheet.Column(6).Width = 7;                 worksheet.Column(7).Width = 7;                 worksheet.Column(8).Width = 10;                worksheet.Column(9).Width = 16;                worksheet.Column(10).Width = 8;                worksheet.Column(11).Width = 10;               worksheet.Column(12).Width = 10;               worksheet.Column(13).Width = 25;               worksheet.Column(14).Width = 10;               worksheet.Column(15).Width = 12;           }
        private void CreateHeader(IXLWorksheet worksheet, DateTime date, string department, string shift)
        {
            if (File.Exists(LOGO_PATH))
            {
                var imageRange = worksheet.Range("A1:O2");
                imageRange.Merge();
                worksheet.Row(1).Height = 45;
                var image = worksheet.AddPicture(LOGO_PATH)
                                   .MoveTo(imageRange.FirstCell())
                                   .Scale(0.35);
                image.Name = $"logo_{worksheet.Name}";
                imageRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                imageRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            }
                        worksheet.Cell("A3").Value = "REQUEST FORM FOR RENDER OVERTIME";
            var titleRange = worksheet.Range("A3:O3");
            titleRange.Merge();
            titleRange.Style.Font.Bold = true;
            titleRange.Style.Font.FontSize = 16;
            titleRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            titleRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#DCDCDC");             titleRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                        worksheet.Cell("A5").Value = "DEPARTMENT";
            worksheet.Cell("A5").Style.Font.Bold = true;
            worksheet.Cell("B5").Value = ":";
            worksheet.Cell("C5").Value = department;
            worksheet.Cell("A6").Value = "SHIFT";
            worksheet.Cell("A6").Style.Font.Bold = true;
            worksheet.Cell("B6").Value = ":";
            worksheet.Cell("C6").Value = shift;
            worksheet.Cell("A7").Value = "DATE";
            worksheet.Cell("A7").Style.Font.Bold = true;
            worksheet.Cell("B7").Value = ":";
            worksheet.Cell("C7").Value = date.ToString("dd MMMM yyyy");
        }
        private int CreateContentTable(IXLWorksheet worksheet, List<OvertimeRequest> requests)
        {
            int currentRow = 9;
            string[] headers = {
                "NO", "Empl Badge No", "Employee Full Name", "Employee Position",
                "Time And Project Request For Overtime",
                "The Reason For Overtime", "Total Overtime", "OT Clasification (code only)"
            };
                        worksheet.Range(currentRow, 1, currentRow + 1, 1).Merge().Value = headers[0];             worksheet.Range(currentRow, 2, currentRow + 1, 2).Merge().Value = headers[1];             worksheet.Range(currentRow, 3, currentRow + 1, 3).Merge().Value = headers[2];             worksheet.Range(currentRow, 4, currentRow + 1, 4).Merge().Value = headers[3];             worksheet.Range(currentRow, 5, currentRow, 12).Merge().Value = headers[4];             worksheet.Range(currentRow, 13, currentRow + 1, 13).Merge().Value = headers[5];             worksheet.Range(currentRow, 14, currentRow + 1, 14).Merge().Value = headers[6];             worksheet.Range(currentRow, 15, currentRow + 1, 15).Merge().Value = headers[7]; 
                        string[] subHeaders = { "From", "Until", "Hours", "Project No.", "Project Name", "Lot Size", "S.O Number", "Target UPH" };
            for (int i = 0; i < subHeaders.Length; i++)
            {
                worksheet.Cell(currentRow + 1, 5 + i).Value = subHeaders[i];
            }
                        var headerRange = worksheet.Range(currentRow, 1, currentRow + 1, 15);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Font.FontSize = 9;
            headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#F0F0F0");
            headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            headerRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            headerRange.Style.Alignment.WrapText = true;
            headerRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            headerRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                        currentRow += 2;
            int startBodyRow = currentRow;
            int no = 1;
            foreach (var req in requests)
            {
                worksheet.Row(currentRow).Style.Font.FontSize = 9;                 worksheet.Cell(currentRow, 1).Value = no++;
                worksheet.Cell(currentRow, 2).Value = req.Employee.EmployeeID;
                worksheet.Cell(currentRow, 3).Value = req.Employee.FullName;
                worksheet.Cell(currentRow, 4).Value = req.Employee.Position ?? "N/A";
                worksheet.Cell(currentRow, 5).Value = req.StartTime.ToString(@"hh\:mm");
                worksheet.Cell(currentRow, 6).Value = req.EndTime.ToString(@"hh\:mm");
                worksheet.Cell(currentRow, 7).Value = req.DurationInHours;
                worksheet.Cell(currentRow, 8).Value = req.ProjectNumber;
                worksheet.Cell(currentRow, 9).Value = req.ProjectName;
                worksheet.Cell(currentRow, 10).Value = req.LotSize;
                worksheet.Cell(currentRow, 11).Value = req.SONumber;
                worksheet.Cell(currentRow, 12).Value = req.TargetUPH;
                worksheet.Cell(currentRow, 13).Value = req.Reason;
                worksheet.Cell(currentRow, 14).Value = req.CalculatedOvertimeHours;
                                int classificationCode = AppRoles.OTClassifications.IndexOf(req.OTClassification) + 1;
                worksheet.Cell(currentRow, 15).Value = classificationCode > 0 ? (int?)classificationCode : null;
                                worksheet.Cell(currentRow, 7).Style.NumberFormat.Format = "0.0";
                worksheet.Cell(currentRow, 14).Style.NumberFormat.Format = "0.0";
                worksheet.Range(currentRow, 5, currentRow, 12).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                worksheet.Range(currentRow, 14, currentRow, 15).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                currentRow++;
            }
            var bodyRange = worksheet.Range(startBodyRow, 1, currentRow - 1, 15);
            bodyRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            bodyRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            bodyRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            return currentRow;
        }
        private void CreateCombinedFooterAndNotes(IXLWorksheet worksheet, int startRow, OvertimeRequest request)
        {
            worksheet.Row(startRow).Height = 20;
            CreateApprovalBlock(worksheet, startRow, "Prepared By:", request.DeptMgrApprovedBy, request.DeptMgrApprovalDate, "A", "D", signaturePath: MANAGER_SIGN_PATH);
            CreateApprovalBlock(worksheet, startRow, "Acknowledge By:", request.OMApprovedBy, request.OMApprovalDate, "E", "H", signaturePath: OM_SIGN_PATH);
            CreateApprovalBlock(worksheet, startRow, "Approved By:", null, null, "I", "L", fixedName: "(Sivakumar Thanupillai)");
                        var noteTitleCell = worksheet.Cell(startRow, 13);
            noteTitleCell.Value = "Note: OT Classification Code:";
            noteTitleCell.Style.Font.Bold = true;
            noteTitleCell.Style.Font.Underline = XLFontUnderlineValues.Single;
            noteTitleCell.Style.Font.FontSize = 9;
            worksheet.Range(startRow, 13, startRow, 15).Merge();
                        for (int i = 0; i < OT_CLASSIFICATION_NOTES.Length; i++)
            {
                var cell = worksheet.Cell(startRow + i + 1, 13);
                cell.Value = $"{i + 1}. {OT_CLASSIFICATION_NOTES[i]}";
                cell.Style.Font.FontSize = 8;
                worksheet.Range(startRow + i + 1, 13, startRow + i + 1, 15).Merge();
            }
        }
        private void CreateApprovalBlock(IXLWorksheet worksheet, int startRow, string title, Employee approver, DateTime? approvalDate, string startCol, string endCol, string fixedName = null, string signaturePath = null)
        {
            var titleCell = worksheet.Cell($"{startCol}{startRow}");
            titleCell.Value = title;
            titleCell.Style.Font.Bold = true;
            titleCell.Style.Font.FontSize = 10;
            var titleRange = worksheet.Range($"{startCol}{startRow}:{endCol}{startRow}");
            titleRange.Merge();
            titleRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            int nameRow = startRow + 5;
            int dateRow = startRow + 6;
            if (signaturePath != null && approver != null && approvalDate.HasValue && File.Exists(signaturePath))
            {
                var signRange = worksheet.Range($"{startCol}{startRow + 1}:{endCol}{nameRow - 1}");
                signRange.Merge();
                signRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                signRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                var picture = worksheet.AddPicture(signaturePath)
                                         .MoveTo(signRange.FirstCell());
                picture.Scale(0.20);
                string picName = $"p_{approver.EmployeeID}_{Guid.NewGuid().ToString().Substring(0, 8)}";
                picture.Name = picName;
            }
            var line1Cell = worksheet.Cell($"{startCol}{nameRow}");
            var line2Cell = worksheet.Cell($"{startCol}{dateRow}");
            if (fixedName != null)
            {
                line1Cell.Value = fixedName;
            }
            else if (approver != null && approvalDate.HasValue)
            {
                line1Cell.Value = $"Digitally Signed by {approver.FullName}";
                line2Cell.Value = $"Signing as: {approver.FullName} at {approvalDate.Value:HH:mm}, {approvalDate.Value:dd MMMM yyyy}";
            }
            else
            {
                line1Cell.Value = "(Pending Approval)";
            }
            var line1Range = worksheet.Range($"{startCol}{nameRow}:{endCol}{nameRow}");
            line1Range.Merge();
            line1Range.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            line1Range.Style.Font.FontSize = 9;
            var line2Range = worksheet.Range($"{startCol}{dateRow}:{endCol}{dateRow}");
            line2Range.Merge();
            line2Range.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            line2Range.Style.Font.FontSize = 8;
            line2Range.Style.Alignment.WrapText = true;
        }
    }
}
public class ShiftChangeExcelService : IShiftChangeExcelService
{
    private static readonly string LOGO_PATH = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "OSI_logo.png");
    private static readonly string MANAGER_SIGN_PATH = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "Sign_BobyGunarso.png");
    public byte[] GenerateShiftChangeSummaryExcel(IEnumerable<ShiftChangeRequest> requests)
    {
        if (requests == null || !requests.Any())
        {
            return System.Array.Empty<byte>();
        }
        using (var workbook = new XLWorkbook())
        {
            var worksheet = workbook.Worksheets.Add("Shift Change Summary");
            SetupPage(worksheet);
            CreateHeader(worksheet);
                        int contentStartRow = 5;
            CreateContentTable(worksheet, contentStartRow, requests);
                        int footerRow = worksheet.LastCellUsed().Address.RowNumber + 5;
            CreateFooter(worksheet, footerRow, requests.First());
            SetColumnWidths(worksheet);
            using (var stream = new MemoryStream())
            {
                workbook.SaveAs(stream);
                return stream.ToArray();
            }
        }
    }
        private void SetupPage(IXLWorksheet worksheet)
    {
        worksheet.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        worksheet.PageSetup.PaperSize = XLPaperSize.A4Paper;
        worksheet.PageSetup.Margins.Top = 0.75;
        worksheet.PageSetup.Margins.Bottom = 0.75;
        worksheet.PageSetup.Margins.Left = 0.75;
        worksheet.PageSetup.Margins.Right = 0.75;
    }
        private void CreateHeader(IXLWorksheet worksheet)
    {
        if (File.Exists(LOGO_PATH))
        {
            var imageRange = worksheet.Range("A1:H1");
            imageRange.Merge();
            worksheet.Row(1).Height = 45;
            var image = worksheet.AddPicture(LOGO_PATH)
                               .MoveTo(imageRange.FirstCell())
                               .Scale(0.25);
            image.Name = $"logo_{worksheet.Name}";
            imageRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            imageRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        }
                worksheet.Cell("A2").Value = "MEMO CHANGE SHIFT";
        var titleRange = worksheet.Range("A2:H2");
        titleRange.Merge();
        titleRange.Style.Font.Bold = true;
        titleRange.Style.Font.FontSize = 16;
        titleRange.Style.Font.Underline = XLFontUnderlineValues.Single;
        titleRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
    }
    private void CreateContentTable(IXLWorksheet worksheet, int startRow, IEnumerable<ShiftChangeRequest> requests)
    {
                worksheet.Range(startRow, 1, startRow + 1, 1).Merge().Value = "NO";
        worksheet.Range(startRow, 2, startRow + 1, 2).Merge().Value = "NAME";
        worksheet.Range(startRow, 3, startRow + 1, 3).Merge().Value = "ID NO.";
        worksheet.Range(startRow, 4, startRow + 1, 4).Merge().Value = "Position";
        worksheet.Range(startRow, 5, startRow, 6).Merge().Value = "SHIFT";
        worksheet.Cell(startRow + 1, 5).Value = "Before";
        worksheet.Cell(startRow + 1, 6).Value = "After";
        worksheet.Range(startRow, 7, startRow + 1, 7).Merge().Value = "DATE";
        worksheet.Range(startRow, 8, startRow + 1, 8).Merge().Value = "Remarks";
        var headerRange = worksheet.Range(startRow, 1, startRow + 1, 8);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#DCDCDC");         headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        headerRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        headerRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        headerRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                int currentRow = startRow + 2;
        int no = 1;
        foreach (var req in requests)
        {
            worksheet.Row(currentRow).Height = 26;
            worksheet.Cell(currentRow, 1).Value = no++;
            worksheet.Cell(currentRow, 2).Value = req.Employee?.FullName ?? "";
            worksheet.Cell(currentRow, 3).Value = req.Employee?.EmployeeID ?? "";
            worksheet.Cell(currentRow, 4).Value = req.Employee?.Position ?? "";
            worksheet.Cell(currentRow, 5).Value = req.StartTimeBefore.ToString(@"hh\:mm");
            worksheet.Cell(currentRow, 6).Value = req.StartTimeAfter.ToString(@"hh\:mm");
            worksheet.Cell(currentRow, 7).Value = req.EffectiveDate;
            worksheet.Cell(currentRow, 7).Style.DateFormat.Format = "dd-MMM-yy";
            worksheet.Cell(currentRow, 8).Value = req.Reason;
                        worksheet.Cell(currentRow, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            worksheet.Cell(currentRow, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            worksheet.Cell(currentRow, 5).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            worksheet.Cell(currentRow, 6).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            worksheet.Cell(currentRow, 7).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            currentRow++;
        }
        var bodyRange = worksheet.Range(startRow + 2, 1, currentRow - 1, 8);
        bodyRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        bodyRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        bodyRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
    }
    private void CreateFooter(IXLWorksheet worksheet, int startRow, ShiftChangeRequest request)
    {
        CreateApprovalBlock(worksheet, startRow, "Prepared By:", request.Requestor, request.RequestDate, "A", "D");
        CreateApprovalBlock(worksheet, startRow, "Acknowledge By:", request.DeptMgrApprovedBy, request.DeptMgrApprovalDate, "E", "H", signaturePath: MANAGER_SIGN_PATH);
    }
    private void CreateApprovalBlock(IXLWorksheet worksheet, int startRow, string title, Employee approver, DateTime? approvalDate, string startCol, string endCol, string signaturePath = null)
    {
        var titleCell = worksheet.Cell($"{startCol}{startRow}");
        titleCell.Value = title;
        titleCell.Style.Font.Bold = true;
        var titleRange = worksheet.Range($"{startCol}{startRow}:{endCol}{startRow}");
        titleRange.Merge();
        titleRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        int nameRow = startRow + 4;
        int dateRow = startRow + 5;
        if (signaturePath != null && approver != null && approvalDate.HasValue && File.Exists(signaturePath))
        {
            var signRange = worksheet.Range($"{startCol}{startRow + 1}:{endCol}{nameRow - 1}");
            signRange.Merge();
            signRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            signRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            var picture = worksheet.AddPicture(signaturePath)
                                     .MoveTo(signRange.FirstCell());
            picture.Scale(0.20);
            string picName = $"p_{approver.EmployeeID}_{Guid.NewGuid().ToString().Substring(0, 8)}";
            picture.Name = picName;
        }
        var line1Cell = worksheet.Cell($"{startCol}{nameRow}");
        var line2Cell = worksheet.Cell($"{startCol}{dateRow}");
        if (approver != null && approvalDate.HasValue)
        {
            line1Cell.Value = $"Digitally Signed by {approver.FullName}";
            line2Cell.Value = $"Signing as: {approver.FullName} at {approvalDate.Value:HH:mm}, {approvalDate.Value:dd MMMM yyyy}";
        }
        else
        {
            line1Cell.Value = "(Pending Approval)";
            line1Cell.Style.Font.FontColor = XLColor.Gray;
        }
        var line1Range = worksheet.Range($"{startCol}{nameRow}:{endCol}{nameRow}");
        line1Range.Merge();
        line1Range.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        line1Range.Style.Font.FontSize = 9;
        var line2Range = worksheet.Range($"{startCol}{dateRow}:{endCol}{dateRow}");
        line2Range.Merge();
        line2Range.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        line2Range.Style.Font.FontSize = 8;
        line2Range.Style.Alignment.WrapText = true;
    }
    private void SetColumnWidths(IXLWorksheet worksheet)
    {
        worksheet.Column(1).Width = 5;            worksheet.Column(2).Width = 22;           worksheet.Column(3).Width = 15;           worksheet.Column(4).Width = 22;           worksheet.Column(5).Width = 12;           worksheet.Column(6).Width = 12;           worksheet.Column(7).Width = 15;           worksheet.Column(8).Width = 25;       }
}
