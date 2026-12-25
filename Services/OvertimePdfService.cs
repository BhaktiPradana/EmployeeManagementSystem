using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EmployeeManagementApp.Models;
using iTextSharp.text;
using iTextSharp.text.pdf;
namespace EmployeeManagementApp.Services
{
    public class OvertimePdfService : IOvertimePdfService
    {

        private static readonly string LOGO_PATH = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "OSI_logo.png");
        private static readonly string FONT_FOLDER = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "fonts");
        private static readonly string HANDWRITING_FONT_PATH = Path.Combine(FONT_FOLDER, "BRS.ttf");
        private static readonly Font FONT_BOLD = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10);
        private static readonly Font FONT_BOLD_TITLE = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14);
        private static readonly Font FONT_NORMAL = FontFactory.GetFont(FontFactory.HELVETICA, 10);
        private static readonly Font FONT_NORMAL_SMALL = FontFactory.GetFont(FontFactory.HELVETICA, 8);
        private static readonly Font FONT_HEADER_CELL = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 8);
        private static readonly Font FONT_VERIFICATION = FontFactory.GetFont(FontFactory.HELVETICA, 5, BaseColor.DARK_GRAY);
        private static readonly Font FONT_SIGNING_AS = FontFactory.GetFont(FontFactory.HELVETICA, 4, BaseColor.GRAY);
        private static readonly BaseFont BASE_FONT_HANDWRITING;
        private static readonly Font FONT_HANDWRITING;
        static OvertimePdfService()
        {
            if (File.Exists(HANDWRITING_FONT_PATH))
            {
                BASE_FONT_HANDWRITING = BaseFont.CreateFont(HANDWRITING_FONT_PATH, BaseFont.IDENTITY_H, BaseFont.EMBEDDED);
            }
            else
            {
                BASE_FONT_HANDWRITING = FontFactory.GetFont(FontFactory.HELVETICA_OBLIQUE, BaseFont.WINANSI, BaseFont.EMBEDDED).BaseFont;
            }
            FONT_HANDWRITING = new Font(BASE_FONT_HANDWRITING, 10, Font.NORMAL, new BaseColor(0, 85, 165));
        }
        public byte[] GenerateOvertimeForm(OvertimeRequest request, IEnumerable<OvertimeRecord> records)
        {
            using var memoryStream = new MemoryStream();
            var document = new Document(PageSize.A4.Rotate(), 15, 15, -30, 40);
            var writer = PdfWriter.GetInstance(document, memoryStream);
            writer.PageEvent = new FooterPageEventHelper();
            document.Open();
            var headerTable = CreateHeader(request.OvertimeDate, request.Employee?.Department ?? "N/A", request.Shift);
            document.Add(headerTable);
            var contentTable = CreateContentTable(records);
            document.Add(contentTable);
            var combinedSection = CreateCombinedFooterAndNotes(request);
            document.Add(combinedSection);
            document.Close();
            return memoryStream.ToArray();
        }
        public byte[] GenerateOvertimeSummaryPdf(ILookup<string, GroupedOvertimeRequest> groupedRequests)
        {
            using var memoryStream = new MemoryStream();
            var document = new Document(PageSize.A4.Rotate(), 15, 15, -30, 40);
            var writer = PdfWriter.GetInstance(document, memoryStream);
            writer.PageEvent = new FooterPageEventHelper();
            document.Open();
            foreach (var departmentGroup in groupedRequests)
            {
                foreach (var dateGroup in departmentGroup)
                {
                    var firstRequest = dateGroup.Requests.FirstOrDefault();
                    if (firstRequest == null) continue;
                    var headerTable = CreateHeader(dateGroup.OvertimeDate, departmentGroup.Key, firstRequest.Shift);
                    document.Add(headerTable);
                    var records = dateGroup.Requests.Select(MapToRecord);
                    var contentTable = CreateContentTable(records);
                    document.Add(contentTable);
                    var combinedSection = CreateCombinedFooterAndNotes(firstRequest);
                    document.Add(combinedSection);
                    document.NewPage();
                }
            }
            document.Close();
            return memoryStream.ToArray();
        }
        #region Private Helper Methods
        private PdfPTable CreateHeader(DateTime date, string department, string shift)
        {
            var headerTable = new PdfPTable(1) { WidthPercentage = 100 };
            headerTable.DefaultCell.Border = Rectangle.NO_BORDER;
            var logoCell = new PdfPCell() { Border = Rectangle.NO_BORDER, HorizontalAlignment = Element.ALIGN_CENTER };
            if (File.Exists(LOGO_PATH))
            {
                Image logo = Image.GetInstance(LOGO_PATH);
                logo.ScaleToFit(250f, 100f);
                logoCell.AddElement(logo);
            }
            logoCell.PaddingBottom = -40f;
            headerTable.AddCell(logoCell);
            var titleCell = new PdfPCell(new Phrase("REQUEST FORM FOR RENDER OVERTIME", FONT_BOLD_TITLE))
            {
                HorizontalAlignment = Element.ALIGN_CENTER,
                VerticalAlignment = Element.ALIGN_MIDDLE,
                BackgroundColor = new BaseColor(220, 220, 220),
                Padding = 3,
                Border = Rectangle.BOX,
                BorderColor = BaseColor.LIGHT_GRAY
            };
            headerTable.AddCell(titleCell);
            titleCell.PaddingBottom = -10f;
            var infoTable = new PdfPTable(3)
            {
                WidthPercentage = 100,
                SpacingBefore = 0f,
                HorizontalAlignment = Element.ALIGN_LEFT
            };
            infoTable.SetWidths(new float[] { 1.5f, 0.2f, 8.3f });
            infoTable.DefaultCell.Border = Rectangle.NO_BORDER;
            AddInfoRow(infoTable, "DEPARTMENT", department);
            AddInfoRow(infoTable, "SHIFT", shift);
            AddInfoRow(infoTable, "DATE", date.ToString("dd MMMM yyyy"));
            var infoCell = new PdfPCell(infoTable) { Border = Rectangle.NO_BORDER };
            headerTable.AddCell(infoCell);
            return headerTable;
        }
        private void AddInfoRow(PdfPTable table, string label, string value)
        {
            table.AddCell(new PdfPCell(new Phrase(label, FONT_BOLD))
            {
                Border = Rectangle.NO_BORDER,
                HorizontalAlignment = Element.ALIGN_LEFT
            });
            table.AddCell(new PdfPCell(new Phrase(":", FONT_BOLD))
            {
                Border = Rectangle.NO_BORDER,
                HorizontalAlignment = Element.ALIGN_CENTER
            });
            table.AddCell(new PdfPCell(new Phrase(value, FONT_NORMAL))
            {
                Border = Rectangle.NO_BORDER,
                HorizontalAlignment = Element.ALIGN_LEFT
            });
        }
        private PdfPTable CreateContentTable(IEnumerable<OvertimeRecord> records)
        {
            var table = new PdfPTable(15) { WidthPercentage = 100, SpacingBefore = 1f };
            float[] columnWidths = { 0.6f, 1.4f, 2.5f, 1.8f, 0.9f, 0.9f, 0.9f, 1.2f, 1.0f, 1.0f, 1.2f, 1.2f, 4.0f, 1.2f, 1.7f };
            table.SetWidths(columnWidths);
            PdfPCell CreateHeaderCell(string text, int rowSpan = 1, int colSpan = 1) => new PdfPCell(new Phrase(text, FONT_HEADER_CELL)) { Rowspan = rowSpan, Colspan = colSpan, HorizontalAlignment = Element.ALIGN_CENTER, VerticalAlignment = Element.ALIGN_MIDDLE, BackgroundColor = new BaseColor(240, 240, 240), Padding = 5 };
            table.AddCell(CreateHeaderCell("NO", 2));
            table.AddCell(CreateHeaderCell("Empl Badge No", 2));
            table.AddCell(CreateHeaderCell("Employee Full Name", 2));
            table.AddCell(CreateHeaderCell("Employee Position", 2));
            table.AddCell(CreateHeaderCell("Time And Project Request For Overtime", 1, 8));
            table.AddCell(CreateHeaderCell("The Reason For Overtime", 2));
            table.AddCell(CreateHeaderCell("Total Overtime", 2));
            table.AddCell(CreateHeaderCell("OT Clasification (code only)", 2));
            table.AddCell(CreateHeaderCell("From"));
            table.AddCell(CreateHeaderCell("Until"));
            table.AddCell(CreateHeaderCell("Hours"));
            table.AddCell(CreateHeaderCell("Project No."));
            table.AddCell(CreateHeaderCell("Project Name"));
            table.AddCell(CreateHeaderCell("Lot Size"));
            table.AddCell(CreateHeaderCell("S.O Number"));
            table.AddCell(CreateHeaderCell("Target UPH"));
            int no = 1;
            foreach (var record in records)
            {
                table.AddCell(new PdfPCell(new Phrase((no++).ToString(), FONT_NORMAL_SMALL)) { HorizontalAlignment = Element.ALIGN_CENTER, Padding = 4 });
                table.AddCell(new PdfPCell(new Phrase(record.BadgeNo, FONT_NORMAL_SMALL)) { Padding = 4 });
                table.AddCell(new PdfPCell(new Phrase(record.FullName, FONT_NORMAL_SMALL)) { Padding = 4 });
                table.AddCell(new PdfPCell(new Phrase(record.Position, FONT_NORMAL_SMALL)) { Padding = 4 });
                table.AddCell(new PdfPCell(new Phrase(record.FromTime, FONT_NORMAL_SMALL)) { HorizontalAlignment = Element.ALIGN_CENTER, Padding = 4 });
                table.AddCell(new PdfPCell(new Phrase(record.UntilTime, FONT_NORMAL_SMALL)) { HorizontalAlignment = Element.ALIGN_CENTER, Padding = 4 });
                table.AddCell(new PdfPCell(new Phrase(record.Hours, FONT_NORMAL_SMALL)) { HorizontalAlignment = Element.ALIGN_CENTER, Padding = 4 });
                table.AddCell(new PdfPCell(new Phrase(record.ProjectNumber, FONT_NORMAL_SMALL)) { HorizontalAlignment = Element.ALIGN_CENTER, Padding = 4 });
                table.AddCell(new PdfPCell(new Phrase(record.ProjectName, FONT_NORMAL_SMALL)) { HorizontalAlignment = Element.ALIGN_CENTER, Padding = 4 });
                table.AddCell(new PdfPCell(new Phrase(record.LotSize, FONT_NORMAL_SMALL)) { HorizontalAlignment = Element.ALIGN_CENTER, Padding = 4 });
                table.AddCell(new PdfPCell(new Phrase(record.SONumber, FONT_NORMAL_SMALL)) { HorizontalAlignment = Element.ALIGN_CENTER, Padding = 4 });
                table.AddCell(new PdfPCell(new Phrase(record.TargetUPH, FONT_NORMAL_SMALL)) { HorizontalAlignment = Element.ALIGN_CENTER, Padding = 4 });
                table.AddCell(new PdfPCell(new Phrase(record.Reason, FONT_NORMAL_SMALL)) { Padding = 4 });
                table.AddCell(new PdfPCell(new Phrase(record.TotalOvertime, FONT_NORMAL_SMALL)) { HorizontalAlignment = Element.ALIGN_CENTER, Padding = 4 });
                table.AddCell(new PdfPCell(new Phrase(record.ClassificationCode.ToString(), FONT_NORMAL_SMALL)) { HorizontalAlignment = Element.ALIGN_CENTER, Padding = 4 });
            }
            return table;
        }
        private PdfPTable CreateClassificationNoteTable()
        {
            var wrapperTable = new PdfPTable(1);
            wrapperTable.DefaultCell.Border = Rectangle.NO_BORDER;
            var noteCell = new PdfPCell { Border = Rectangle.NO_BORDER, Padding = 5 };
            var title = new Paragraph("Note: OT Classification Code:", new Font(FONT_BOLD.BaseFont, 8, Font.BOLD | Font.UNDERLINE));
            noteCell.AddElement(title);
            var list = new List(false, 6f);
            list.SetListSymbol("");
            list.IndentationLeft = 6f;
            var classifications = new[]
            {
                    "Rework", "Material Late", "Additional Project", "FA Run", "QA Support",
                    "Eng. Support", "Repair and Maintenance", "Store / Planning Support",
                    "Testing / Debugging", "Reporting / admin", "Others (please specify)"
                };
            for (int i = 0; i < classifications.Length; i++)
            {
                var listItem = new ListItem($"{i + 1}. {classifications[i]}", FONT_NORMAL_SMALL);
                list.Add(listItem);
            }
            noteCell.AddElement(list);
            wrapperTable.AddCell(noteCell);
            return wrapperTable;
        }
        private PdfPTable CreateCombinedFooterAndNotes(OvertimeRequest request)
        {
            var mainTable = new PdfPTable(2)
            {
                WidthPercentage = 100,
                SpacingBefore = 10f
            };
            mainTable.SetWidths(new float[] { 8f, 2.5f });
            var signatureCell = new PdfPCell { Border = Rectangle.NO_BORDER };
            var footerTable = CreateFooter(request);
            footerTable.SpacingBefore = 0; 
            signatureCell.AddElement(footerTable);
            mainTable.AddCell(signatureCell);
            var noteCell = new PdfPCell { Border = Rectangle.NO_BORDER };
            var noteTable = CreateClassificationNoteTable();
            noteCell.AddElement(noteTable);
            mainTable.AddCell(noteCell);
            return mainTable;
        }
        private PdfPTable CreateFooter(OvertimeRequest request)
        {
            var footerTable = new PdfPTable(3) { WidthPercentage = 100, SpacingBefore = 5f };
            footerTable.DefaultCell.Border = Rectangle.NO_BORDER;
            Employee preparedByApprover;
            DateTime? preparedByDate;
            Employee acknowledgeByApprover;
            DateTime? acknowledgeByDate;
            bool isOperationalClerk = request.Employee?.Department?.Trim().Equals("Operational", StringComparison.OrdinalIgnoreCase) == true &&
                                     request.Employee?.Role?.Trim().Equals("Clerk", StringComparison.OrdinalIgnoreCase) == true;

            if (isOperationalClerk)
            {
                preparedByApprover = request.Employee;
                preparedByDate = request.RequestDate;

                acknowledgeByApprover = request.OMApprovedBy;
                acknowledgeByDate = request.OMApprovalDate;
            }
            else
            {
                preparedByApprover = request.DeptMgrApprovedBy ??
                                     (request.OMApprovedByID != null ? request.SelectedApprover : null);
                preparedByDate = request.DeptMgrApprovalDate ?? request.OMApprovalDate;

                acknowledgeByApprover = request.OMApprovedBy;
                acknowledgeByDate = request.OMApprovalDate;
            }
            footerTable.AddCell(CreateApprovalCell("Prepared By:", preparedByApprover, preparedByDate));
            footerTable.AddCell(CreateApprovalCell("Acknowledge By:", acknowledgeByApprover, acknowledgeByDate));

            var approvedByCell = new PdfPCell
            {
                Border = Rectangle.NO_BORDER,
                HorizontalAlignment = Element.ALIGN_CENTER,
                VerticalAlignment = Element.ALIGN_TOP,
                Padding = 5
            };
            approvedByCell.AddElement(new Paragraph("Approved By:", FONT_BOLD));
            var namePara = new Paragraph("\n\n\n(Sivakumar Thanupillai)", FONT_NORMAL)
            {
                SpacingBefore = 20f
            };
            approvedByCell.AddElement(namePara);
            footerTable.AddCell(approvedByCell);

            return footerTable;
        }
        public class FooterPageEventHelper : PdfPageEventHelper
        {
            private readonly Font footerFont = FontFactory.GetFont(FontFactory.HELVETICA, 8, Font.NORMAL, BaseColor.BLACK);
            public override void OnEndPage(PdfWriter writer, Document document)
            {
                var table = new PdfPTable(2)
                {
                    TotalWidth = document.PageSize.Width - document.LeftMargin - document.RightMargin,
                    LockedWidth = true
                };
                var leftCell = new PdfPCell(new Phrase("F-03-08 Rev A", footerFont))
                {
                    Border = Rectangle.NO_BORDER,
                    HorizontalAlignment = Element.ALIGN_LEFT
                };
                var rightCell = new PdfPCell(new Phrase("Effective date: 4 Jun 10", footerFont))
                {
                    Border = Rectangle.NO_BORDER,
                    HorizontalAlignment = Element.ALIGN_RIGHT
                };
                table.AddCell(leftCell);
                table.AddCell(rightCell);
                table.WriteSelectedRows(0, -1, document.LeftMargin, document.BottomMargin - 10, writer.DirectContent);
            }
        }
        private OvertimeRecord MapToRecord(OvertimeRequest request)
        {
            return new OvertimeRecord
            {
                BadgeNo = request.Employee.EmployeeID,
                FullName = request.Employee.FullName,
                Position = request.Employee.Position ?? "N/A",
                FromTime = request.StartTime.ToString(@"hh\:mm"),
                UntilTime = request.EndTime.ToString(@"hh\:mm"),
                Hours = request.DurationInHours.ToString("F1"),
                ProjectNumber = request.ProjectNumber,
                ProjectName = request.ProjectName,
                LotSize = request.LotSize,
                SONumber = request.SONumber,
                TargetUPH = request.TargetUPH,
                Reason = request.Reason,
                TotalOvertime = request.CalculatedOvertimeHours.ToString("F1"),
                ClassificationCode = (AppRoles.OTClassifications.IndexOf(request.OTClassification) + 1)
            };
        }
        private PdfPCell CreateApprovalCell(string title, Employee approver, DateTime? approvalDate)
        {
            var cell = new PdfPCell
            {
                Border = Rectangle.NO_BORDER,
                HorizontalAlignment = Element.ALIGN_CENTER,
                VerticalAlignment = Element.ALIGN_TOP,
                Padding = 5
            };
            cell.AddElement(new Paragraph(title, FONT_BOLD));
            if (approver == null || !approvalDate.HasValue)
            {
                var pendingPara = new Paragraph("(Pending Approval)", FONT_SIGNING_AS) { SpacingBefore = 40f };
                cell.AddElement(pendingPara);
                return cell;
            }
            var signatureTable = new PdfPTable(2)
            {
                WidthPercentage = 100,
                SpacingBefore = 4f
            };
            signatureTable.SetWidths(new float[] { 1f, 20f });
            signatureTable.DefaultCell.Border = Rectangle.NO_BORDER;
            var xMarkFont = new Font(BASE_FONT_HANDWRITING, 8, Font.NORMAL);
            var xMark = new Paragraph("X", xMarkFont);
            var xCell = new PdfPCell(xMark)
            {
                Border = Rectangle.NO_BORDER,
                VerticalAlignment = Element.ALIGN_TOP,
                PaddingTop = 8
            };
            signatureTable.AddCell(xCell);
            var textCell = new PdfPCell() { Border = Rectangle.NO_BORDER };
            var signatureName = new Paragraph(approver.FullName, FONT_HANDWRITING)
            {
                SpacingAfter = -10f,
                Leading = 15f
            };
            textCell.AddElement(signatureName);
            var lineSeparator = new iTextSharp.text.pdf.draw.LineSeparator(1f, 100f, new BaseColor(0, 85, 165), Element.ALIGN_CENTER, -2f);
            var line = new Paragraph(new Chunk(lineSeparator));
            textCell.AddElement(line);
            var verificationText = new Paragraph($"Digitally Signed by {approver.FullName}", FONT_VERIFICATION) { SpacingBefore = 2f };
            textCell.AddElement(verificationText);
            var signingAsText = new Paragraph($"Signing as: {approver.FullName} at {approvalDate.Value.ToString("h:mm tt, dd MMM yyyy")}", FONT_SIGNING_AS);
            textCell.AddElement(signingAsText);
            signatureTable.AddCell(textCell);
            cell.AddElement(signatureTable);
            return cell;
        }
        #endregion
    }
}