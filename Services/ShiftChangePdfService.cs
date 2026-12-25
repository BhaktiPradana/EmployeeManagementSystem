using EmployeeManagementApp.Models;
using EmployeeManagementApp.Services;
using iTextSharp.text;
using iTextSharp.text.pdf;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
namespace EmployeeManagementApp.Services
{
    public class ShiftChangePdfService : IShiftChangePdfService
    {
        private static readonly string LOGO_PATH = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "OSI_logo.png");
        private static readonly string FONT_FOLDER = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "fonts");
        private static readonly string HANDWRITING_FONT_PATH = Path.Combine(FONT_FOLDER, "BRS.ttf");
        private static readonly Font FONT_BOLD_TITLE = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14, Font.UNDERLINE);
        private static readonly Font FONT_BOLD = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10);
        private static readonly Font FONT_NORMAL = FontFactory.GetFont(FontFactory.HELVETICA, 10);
        private static readonly Font FONT_HEADER_CELL = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9);
        private static readonly Font FONT_VERIFICATION = FontFactory.GetFont(FontFactory.HELVETICA, 9, BaseColor.DARK_GRAY);
        private static readonly Font FONT_SIGNING_AS = FontFactory.GetFont(FontFactory.HELVETICA, 8, BaseColor.GRAY);
        private static readonly BaseFont BASE_FONT_HANDWRITING;
        private static readonly Font FONT_HANDWRITING;
        static ShiftChangePdfService()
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
        public byte[] GenerateShiftChangeForm(ShiftChangeRequest request)
        {
            return GeneratePdfInternal(new List<ShiftChangeRequest> { request }, true);
        }
        public byte[] GenerateShiftChangeSummaryPdf(List<ShiftChangeRequest> requests)
        {
            return GeneratePdfInternal(requests, false);
        }
        private byte[] GeneratePdfInternal(List<ShiftChangeRequest> requests, bool isSingleForm)
        {
            if (requests == null || !requests.Any()) return Array.Empty<byte>();
            using var memoryStream = new MemoryStream();
            var document = new Document(PageSize.A4.Rotate(), 36, 36, 36, 36);
            var writer = PdfWriter.GetInstance(document, memoryStream);
            document.Open();
            var headerTable = new PdfPTable(1) { WidthPercentage = 100 };
            headerTable.DefaultCell.Border = Rectangle.NO_BORDER;
            var logoCell = new PdfPCell() { Border = Rectangle.NO_BORDER, HorizontalAlignment = Element.ALIGN_CENTER };
            if (File.Exists(LOGO_PATH))
            {
                Image logo = Image.GetInstance(LOGO_PATH);
                logo.ScaleToFit(150f, 70f);
                logoCell.AddElement(logo);
            }
            headerTable.AddCell(logoCell);
            var titleCell = new PdfPCell(new Phrase("MEMO CHANGE SHIFT", FONT_BOLD_TITLE))
            {
                HorizontalAlignment = Element.ALIGN_CENTER,
                VerticalAlignment = Element.ALIGN_MIDDLE,
                Padding = 8,
                Border = Rectangle.NO_BORDER
            };
            headerTable.AddCell(titleCell);
            document.Add(headerTable);
                        var contentTable = new PdfPTable(8);
            contentTable.WidthPercentage = 100;
            contentTable.SetWidths(new float[] { 0.5f, 2f, 1.5f, 2f, 1f, 1f, 1.5f, 2.5f });
            PdfPCell CreateHeaderCell(string text, int rowSpan = 1, int colSpan = 1) => new PdfPCell(new Phrase(text, FONT_HEADER_CELL)) { Rowspan = rowSpan, Colspan = colSpan, HorizontalAlignment = Element.ALIGN_CENTER, VerticalAlignment = Element.ALIGN_MIDDLE, BackgroundColor = new BaseColor(220, 220, 220), Padding = 5 };
            contentTable.AddCell(CreateHeaderCell("NO", 2));
            contentTable.AddCell(CreateHeaderCell("NAME", 2));
            contentTable.AddCell(CreateHeaderCell("ID NO.", 2));
            contentTable.AddCell(CreateHeaderCell("Position", 2));
            contentTable.AddCell(CreateHeaderCell("SHIFT", 1, 2));
            contentTable.AddCell(CreateHeaderCell("DATE", 2));
            contentTable.AddCell(CreateHeaderCell("Remarks", 2));
                        contentTable.AddCell(CreateHeaderCell("Before"));
            contentTable.AddCell(CreateHeaderCell("After"));
                        int no = 1;
            PdfPCell CreateDataCell(string text, int alignment = Element.ALIGN_LEFT) => new PdfPCell(new Phrase(text, FONT_NORMAL)) { HorizontalAlignment = alignment, VerticalAlignment = Element.ALIGN_MIDDLE, Padding = 4, MinimumHeight = 35 };
            foreach (var request in requests)
            {
                contentTable.AddCell(CreateDataCell((no++).ToString(), Element.ALIGN_CENTER));
                contentTable.AddCell(CreateDataCell(request.Employee?.FullName ?? ""));
                contentTable.AddCell(CreateDataCell(request.Employee?.EmployeeID ?? "", Element.ALIGN_CENTER));
                contentTable.AddCell(CreateDataCell(request.Employee?.Position ?? ""));
                string shiftBeforeTime = $"{request.StartTimeBefore:hh\\:mm}";
                contentTable.AddCell(CreateDataCell(shiftBeforeTime, Element.ALIGN_CENTER));
                string shiftAfterTime = $"{request.StartTimeAfter:hh\\:mm}";
                contentTable.AddCell(CreateDataCell(shiftAfterTime, Element.ALIGN_CENTER));
                contentTable.AddCell(CreateDataCell(request.EffectiveDate.ToString("dd-MMM-yy"), Element.ALIGN_CENTER));
                contentTable.AddCell(CreateDataCell(request.Reason));
            }
            document.Add(contentTable);
                        var footerTable = new PdfPTable(2) { WidthPercentage = 100, SpacingBefore = 80f };
            footerTable.DefaultCell.Border = Rectangle.NO_BORDER;
            var firstRequest = requests.First();
            Employee finalApprover = firstRequest.DeptMgrApprovedBy;
            DateTime? finalApprovalDate = firstRequest.DeptMgrApprovalDate;
            footerTable.AddCell(CreateApprovalCell("Prepared By:", firstRequest.Requestor, firstRequest.RequestDate));
            footerTable.AddCell(CreateApprovalCell("Acknowledge By:", finalApprover, finalApprovalDate));
            document.Add(footerTable);
            document.Close();
            writer.Close();
            return memoryStream.ToArray();
        }
        private PdfPCell CreateApprovalCell(string title, Employee approver, DateTime? approvalDate)
        {
            var cell = new PdfPCell { Border = Rectangle.NO_BORDER, HorizontalAlignment = Element.ALIGN_CENTER, VerticalAlignment = Element.ALIGN_TOP, Padding = 5 };
            cell.AddElement(new Paragraph(title, FONT_BOLD));
            if (approver == null || !approvalDate.HasValue)
            {
                var pendingPara = new Paragraph("(Pending Approval)", FONT_SIGNING_AS) { SpacingBefore = 60f };
                cell.AddElement(pendingPara);
                return cell;
            }
            var signatureTable = new PdfPTable(2) { WidthPercentage = 100, SpacingBefore = 10f };
            signatureTable.SetWidths(new float[] { 1f, 9f });
            signatureTable.DefaultCell.Border = Rectangle.NO_BORDER;
            var xMark = new Paragraph("X", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14));
            var xCell = new PdfPCell(xMark) { Border = Rectangle.NO_BORDER, VerticalAlignment = Element.ALIGN_TOP, PaddingTop = 8 };
            signatureTable.AddCell(xCell);
            var textCell = new PdfPCell() { Border = Rectangle.NO_BORDER };
            var signatureName = new Paragraph(approver.FullName, FONT_HANDWRITING) { SpacingAfter = 2f };
            textCell.AddElement(signatureName);
            var line = new Paragraph(new Chunk(new iTextSharp.text.pdf.draw.LineSeparator(1f, 100f, new BaseColor(0, 85, 165), Element.ALIGN_CENTER, 0)));
            textCell.AddElement(line);
            var verificationText = new Paragraph($"Digitally Signed by {approver.FullName}", FONT_VERIFICATION) { SpacingBefore = 2f };
            textCell.AddElement(verificationText);
            var signingAsText = new Paragraph($"Signing as: {approver.FullName} at {approvalDate.Value:h:mm tt, dd MMM yyyy}", FONT_SIGNING_AS);
            textCell.AddElement(signingAsText);
            signatureTable.AddCell(textCell);
            cell.AddElement(signatureTable);
            return cell;
        }
    }
}