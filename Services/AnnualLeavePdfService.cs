using EmployeeManagementApp.Models;
using iTextSharp.text;
using iTextSharp.text.pdf;
using iTextSharp.text.pdf.draw; 
using Microsoft.AspNetCore.Hosting;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
namespace EmployeeManagementApp.Services
{
    public class AnnualLeavePdfService : IAnnualLeavePdfService
    {
        private static readonly string FONT_FOLDER = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "fonts");
        private static readonly string ARIAL_FONT_PATH = Path.Combine(FONT_FOLDER, "arial.ttf");
        private static readonly string HANDWRITING_FONT_PATH = Path.Combine(FONT_FOLDER, "BRS.ttf");
        private static readonly string CIRCLE_IMAGE_PATH = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "lingkaran_biru.png");
        private static readonly BaseFont BASE_FONT_ARIAL;
        private static readonly BaseFont BASE_FONT_HANDWRITING;
        private static readonly Image CIRCLE_IMAGE; 
        private static readonly Font FONT_NORMAL;
        private static readonly Font FONT_BOLD;
        private static readonly Font FONT_TITLE;
        private static readonly Font FONT_UNDERLINE;
        private static readonly Font FONT_HANDWRITING;
        private static readonly Font FONT_VERIFICATION;
        private static readonly Font FONT_SIGNING_AS;
        static AnnualLeavePdfService()
        {
            BASE_FONT_ARIAL = BaseFont.CreateFont(ARIAL_FONT_PATH, BaseFont.IDENTITY_H, BaseFont.EMBEDDED);
            if (File.Exists(HANDWRITING_FONT_PATH))
            {
                BASE_FONT_HANDWRITING = BaseFont.CreateFont(HANDWRITING_FONT_PATH, BaseFont.IDENTITY_H, BaseFont.EMBEDDED);
            }
            else
            {
                BASE_FONT_HANDWRITING = FontFactory.GetFont(FontFactory.HELVETICA_OBLIQUE, BaseFont.WINANSI, BaseFont.EMBEDDED).BaseFont;
            }
            if (File.Exists(CIRCLE_IMAGE_PATH))
            {
                CIRCLE_IMAGE = Image.GetInstance(CIRCLE_IMAGE_PATH);
            }
            FONT_NORMAL = new Font(BASE_FONT_ARIAL, 11, Font.NORMAL, BaseColor.BLACK);
            FONT_BOLD = new Font(BASE_FONT_ARIAL, 11, Font.BOLD, BaseColor.BLACK);
            FONT_TITLE = new Font(BASE_FONT_ARIAL, 14, Font.BOLD, BaseColor.BLACK);
            FONT_UNDERLINE = new Font(BASE_FONT_ARIAL, 14, Font.BOLD | Font.UNDERLINE, BaseColor.BLACK);
            FONT_HANDWRITING = new Font(BASE_FONT_HANDWRITING, 20, Font.NORMAL, new BaseColor(0, 85, 165));
            FONT_VERIFICATION = new Font(BASE_FONT_ARIAL, 6, Font.ITALIC, BaseColor.DARK_GRAY);
            FONT_SIGNING_AS = new Font(BASE_FONT_ARIAL, 5, Font.ITALIC, BaseColor.GRAY);
        }
        private readonly IWebHostEnvironment _hostEnvironment;
        public AnnualLeavePdfService(IWebHostEnvironment hostEnvironment)
        {
            _hostEnvironment = hostEnvironment;
        }
        public byte[] GenerateAnnualLeaveFormPdf(AnnualLeaveRequest request)
        {
            using (var memoryStream = new MemoryStream())
            {
                var document = new Document(PageSize.A4, 36, 36, 85, 60);
                var writer = PdfWriter.GetInstance(document, memoryStream);
                var pageEvent = new AnnualLeavePdfPageEventHelper(_hostEnvironment);
                writer.PageEvent = pageEvent;
                document.Open();
                var title = new Paragraph("''PERMINTAAN CUTI''", FONT_UNDERLINE) { Alignment = Element.ALIGN_CENTER, SpacingAfter = 2 };
                var subtitle = new Paragraph("''ANNUAL LEAVE''", FONT_TITLE) { Alignment = Element.ALIGN_CENTER, SpacingAfter = 6 };
                document.Add(title);
                document.Add(subtitle);
                var p1 = new Paragraph("Yang bersangkutan di bawah ini :", FONT_NORMAL);
                p1.Alignment = Element.ALIGN_LEFT;
                document.Add(p1);
                document.Add(new Paragraph(" ", FONT_NORMAL));
                var detailsTable = new PdfPTable(new float[] { 1.5f, 0.2f, 4f }) { WidthPercentage = 100 };
                detailsTable.DefaultCell.Border = Rectangle.NO_BORDER;
                AddDetailRow(detailsTable, "Nama", request.Employee?.FullName);
                AddDetailRow(detailsTable, "Emp No", request.Employee?.EmployeeID);
                AddDetailRow(detailsTable, "Posisi", request.Employee?.Position);
                AddDetailRow(detailsTable, "Department", request.Employee?.Department);
                AddDetailRow(detailsTable, "Tanggal Masuk", request.Employee?.JoinDate?.ToString("dd MMMM yyyy"));
                document.Add(detailsTable);
                document.Add(new Paragraph(" ", FONT_NORMAL));
                var FONT_TABEL_KECIL = new Font(BASE_FONT_ARIAL, 10f, Font.NORMAL);
                var leaveDetailsTable = new PdfPTable(new float[] { 2.2f, 0.2f, 4f }) { WidthPercentage = 100 };
                leaveDetailsTable.DefaultCell.Border = Rectangle.NO_BORDER;
                leaveDetailsTable.DefaultCell.HorizontalAlignment = Element.ALIGN_LEFT;
                AddDetailRow(leaveDetailsTable, "     Mengajukan izin cuti yang ke", "----------------------", FONT_TABEL_KECIL);
                AddDetailRow(leaveDetailsTable, "Tgl Pengambilan cuti terakhir", " ", FONT_TABEL_KECIL);
                AddDetailRow(leaveDetailsTable, "Permintaan cuti pada tanggal", $"{request.StartDate:dd MMMM yyyy} s/d {request.EndDate:dd MMMM yyyy}     Total hari = {request.TotalDays} day", FONT_TABEL_KECIL);
                document.Add(leaveDetailsTable);
                var p2 = new Paragraph("Untuk Keperluan : (Diminta untuk Dilingkar)", FONT_NORMAL);
                p2.Alignment = Element.ALIGN_LEFT;
                document.Add(p2);
                AddLeaveTypeOption(writer, document, "A. Cuti Tahunan.", request.LeaveType == LeaveType.Annual);
                AddLeaveTypeOption(writer, document, "B. Cuti Panjang ( Long Leave ) 1 / 2", request.LeaveType == LeaveType.LongService);
                AddLeaveTypeOption(writer, document, "C. Cuti Kawin atau Melahirkan.", request.LeaveType == LeaveType.Special);
                AddLeaveTypeOption(writer, document, "D. Dan lain – lain ..……………………………", request.LeaveType == LeaveType.Other, request.OtherReason);
                #region Document Remainder
                var p3 = new Paragraph("\nDemikian surat cuti ini dibuat dengan sebenarnya dan segala sesuatu yang terjadi pada masa cuti menjadi tanggung jawab saya sepenuhnya.", FONT_NORMAL) { Alignment = Element.ALIGN_LEFT };
                document.Add(p3);
                var p4 = new Paragraph("\nSebelumnya saya ucapkan terima kasih atas izin cuti yang diberikan.", FONT_NORMAL) { Alignment = Element.ALIGN_LEFT };
                document.Add(p4);
                var p5 = new Paragraph("Terima kasih atas perhatiannya.", FONT_NORMAL) { Alignment = Element.ALIGN_LEFT };
                document.Add(p5);
                var topSignaturesTable = new PdfPTable(3) { WidthPercentage = 100, SpacingBefore = 20 };
                topSignaturesTable.DefaultCell.Border = Rectangle.NO_BORDER;
                topSignaturesTable.AddCell(CreateDigitalSignatureCell("Pemohon, *)", request.Requestor, request.RequestDate));
                topSignaturesTable.AddCell(CreateDigitalSignatureCell("Disetujui,", request.Approval1By, request.Approval1Date, "(Approval 1)"));
                if (request.DeptMgrApprovedBy != null && request.DeptMgrApprovalDate.HasValue)
                {
                    topSignaturesTable.AddCell(CreateDigitalSignatureCell("Disetujui,", request.DeptMgrApprovedBy, request.DeptMgrApprovalDate, "Department Head"));
                }
                else
                {
                    topSignaturesTable.AddCell(CreateEmptySignaturePlaceholder("Disetujui,", "Department Head"));
                }
                document.Add(topSignaturesTable);
                var knownByPara = new Paragraph("Diketahui,", FONT_NORMAL)
                {
                    Alignment = Element.ALIGN_CENTER,
                    SpacingBefore = 15
                };
                document.Add(knownByPara);
                var bottomSignaturesTable = new PdfPTable(2) { WidthPercentage = 100, SpacingBefore = 10 };
                bottomSignaturesTable.DefaultCell.Border = Rectangle.NO_BORDER;
                bottomSignaturesTable.AddCell(CreateBottomSignatureCell("Personalia", Element.ALIGN_LEFT));
                if (request.OMApprovedBy != null && request.OMApprovalDate.HasValue)
                {
                    bottomSignaturesTable.AddCell(CreateDigitalSignatureCell("", request.OMApprovedBy, request.OMApprovalDate, "Operational Manager"));
                }
                else
                {
                    bottomSignaturesTable.AddCell(CreateBottomSignatureCell("Operational Manager", Element.ALIGN_CENTER));
                }
                document.Add(bottomSignaturesTable);
                #endregion
                document.Close();
                return memoryStream.ToArray();
            }
        }
        #region Helper Methods
        private void AddLeaveTypeOption(PdfWriter writer, Document doc, string text, bool isSelected, string otherReason = null)
        {
            var table = new PdfPTable(1);
            table.WidthPercentage = 100;
            table.DefaultCell.Border = Rectangle.NO_BORDER;
            table.DefaultCell.PaddingLeft = 15; 
            var p = new Paragraph();
            var textChunk = new Chunk(text, FONT_NORMAL);
            p.Add(textChunk);
            if (isSelected && !string.IsNullOrEmpty(otherReason))
            {
                p.Add(new Chunk(" " + otherReason, new Font(BASE_FONT_ARIAL, 11, Font.UNDERLINE)));
            }
            var cell = new PdfPCell(p) { Border = Rectangle.NO_BORDER, PaddingLeft = 30, PaddingBottom = 5 };
            table.AddCell(cell);
            doc.Add(table);
            if (isSelected && CIRCLE_IMAGE != null)
            {
                float currentY = writer.GetVerticalPosition(true);
                ColumnText ct = new ColumnText(null);
                ct.AddElement(p);
                float paragraphHeight = 14;
                float xPos = doc.LeftMargin + cell.PaddingLeft - 4;
                float yPos = currentY + table.TotalHeight - paragraphHeight - 2;
                CIRCLE_IMAGE.ScaleToFit(15f, 15f);
                CIRCLE_IMAGE.SetAbsolutePosition(xPos, yPos);
                writer.DirectContent.AddImage(CIRCLE_IMAGE);
            }
        }
        private PdfPCell CreateEmptySignaturePlaceholder(string title, string role)
        {
            var cell = new PdfPCell
            {
                Border = Rectangle.NO_BORDER,
                HorizontalAlignment = Element.ALIGN_CENTER,
                VerticalAlignment = Element.ALIGN_TOP,
                Padding = 2
            };
            cell.AddElement(new Paragraph(title, FONT_NORMAL));
            var p1 = new Paragraph("Sign : ____________________", FONT_NORMAL) { SpacingBefore = 20f };
            cell.AddElement(p1);
            var p2 = new Paragraph($"({role})", FONT_NORMAL);
            cell.AddElement(p2);
            return cell;
        }
        #region Unchanged Helper Methods
        private PdfPCell CreateDigitalSignatureCell(string title, Employee approver, DateTime? approvalDate, string role = null)
        {
            var cell = new PdfPCell
            {
                Border = Rectangle.NO_BORDER,
                HorizontalAlignment = Element.ALIGN_CENTER,
                VerticalAlignment = Element.ALIGN_TOP,
                Padding = 2
            };
            cell.AddElement(new Paragraph(title, FONT_NORMAL));
            if (approver == null || !approvalDate.HasValue)
            {
                if (role == "(Approval 1)")
                {
                    var p1 = new Paragraph("Sign : ____________________", FONT_NORMAL)
                    {
                        SpacingBefore = 24f
                    };
                    p1.Alignment = Element.ALIGN_LEFT;
                    var p2 = new Paragraph("( Nama )", FONT_NORMAL);
                    p2.Alignment = Element.ALIGN_LEFT;
                    cell.AddElement(p1);
                    cell.AddElement(p2);
                }
                else
                {
                    var pendingPara = new Paragraph("\n\n\n(Pending Signature)", new Font(BASE_FONT_ARIAL, 8, Font.ITALIC, BaseColor.GRAY)) { SpacingBefore = 30f };
                    cell.AddElement(pendingPara);
                }
                return cell;
            }
            var signatureTable = new PdfPTable(1) { WidthPercentage = 100, SpacingBefore = 10f };
            signatureTable.DefaultCell.Border = Rectangle.NO_BORDER;
            var textCell = new PdfPCell() { Border = Rectangle.NO_BORDER, HorizontalAlignment = Element.ALIGN_CENTER };
            var signatureName = new Paragraph(approver.FullName, FONT_HANDWRITING) { Leading = 8f };
            textCell.AddElement(signatureName);
            var lineSeparator = new LineSeparator(1f, 100f, BaseColor.BLACK, Element.ALIGN_CENTER, -1f);
            var line = new Paragraph(new Chunk(lineSeparator));
            textCell.AddElement(line);
            var namePara = new Paragraph(approver.FullName, FONT_NORMAL);
            textCell.AddElement(namePara);
            if (role != null)
            {
                textCell.AddElement(new Paragraph(role, new Font(BASE_FONT_ARIAL, 9)));
            }
            var verificationText = new Paragraph($"Digitally Signed by {approver.FullName}", FONT_VERIFICATION) { SpacingBefore = 2f };
            textCell.AddElement(verificationText);
            var signingAsText = new Paragraph($"Signed at: {approvalDate.Value:h:mm tt, dd MMM yyyy}", FONT_SIGNING_AS);
            textCell.AddElement(signingAsText);
            signatureTable.AddCell(textCell);
            cell.AddElement(signatureTable);
            return cell;
        }
        private void AddDetailRow(PdfPTable table, string label, string value)
        {
            table.AddCell(new Phrase(label, FONT_NORMAL));
            table.AddCell(new Phrase(":", FONT_NORMAL));
            table.AddCell(new Phrase(value ?? "-", FONT_NORMAL));
        }
        private void AddDetailRow(PdfPTable table, string label, string value, Font font)
        {
            table.AddCell(new Phrase(label, font));
            table.AddCell(new Phrase(":", font));
            table.AddCell(new Phrase(value, font));
        }
        private PdfPCell CreateBottomSignatureCell(string title, int alignment = Element.ALIGN_LEFT)
        {
            var cell = new PdfPCell { Border = Rectangle.NO_BORDER, HorizontalAlignment = alignment };
            cell.PaddingTop = 20;
            var p1 = new Paragraph("Sign : ____________________", FONT_NORMAL)
            {
                Alignment = alignment
            };
            var p2 = new Paragraph(title, FONT_NORMAL)
            {
                Alignment = alignment
            };
            if (alignment == Element.ALIGN_RIGHT)
            {
                p2.IndentationRight = 50f;
            }
            cell.AddElement(p1);
            cell.AddElement(p2);
            return cell;
        }
        #endregion
        #endregion
        public byte[] GenerateAnnualLeaveSummaryPdf(List<AnnualLeaveRequest> requests)
        {
            if (requests != null && requests.Any())
                return GenerateAnnualLeaveFormPdf(requests.First());
            return new byte[0];
        }
    }
    public class AnnualLeavePdfPageEventHelper : PdfPageEventHelper
    {
        private readonly IWebHostEnvironment _hostEnvironment;
        private readonly Font fontFooter;
        private Image _logo;
        private PdfPTable _addressTable;
        public AnnualLeavePdfPageEventHelper(IWebHostEnvironment hostEnvironment)
        {
            _hostEnvironment = hostEnvironment;
            var fontPath = Path.Combine(_hostEnvironment.WebRootPath, "fonts", "arial.ttf");
            var baseFont = BaseFont.CreateFont(fontPath, BaseFont.IDENTITY_H, BaseFont.EMBEDDED);
            fontFooter = new Font(baseFont, 8, Font.NORMAL, BaseColor.BLACK);
            var logoPath = Path.Combine(_hostEnvironment.WebRootPath, "images", "OSI_Logo.png");
            if (File.Exists(logoPath))
            {
                _logo = Image.GetInstance(logoPath);
                _logo.ScaleToFit(400f, 150f); 
            }
            _addressTable = new PdfPTable(1) { WidthPercentage = 32 }; 
            _addressTable.DefaultCell.Border = Rectangle.NO_BORDER;
            _addressTable.DefaultCell.HorizontalAlignment = Element.ALIGN_LEFT;
            var fontNormal = new Font(baseFont, 9);
            _addressTable.AddCell(new Phrase("PT. OSI ELECTRONICS", new Font(baseFont, 9, Font.BOLD)));
            _addressTable.AddCell(new Phrase("Cammo Industrial Park, Blok F No. 3A", fontNormal));
            _addressTable.AddCell(new Phrase("Batam Centre, Batam-Indonesia", fontNormal));
            _addressTable.AddCell(new Phrase("Telp: 62-778 4036328 , 4036323", fontNormal));
            _addressTable.AddCell(new Phrase("Fax : 62-778 474 557", fontNormal));
        }
        public override void OnStartPage(PdfWriter writer, Document document)
        {
            base.OnStartPage(writer, document);
            float lineSeparatorY = document.PageSize.Height - 85;
            if (_logo != null)
            {
                float logoY = lineSeparatorY - 30;
                _logo.SetAbsolutePosition(document.LeftMargin, logoY);
                writer.DirectContentUnder.AddImage(_logo);
            }
            _addressTable.TotalWidth = document.PageSize.Width * (_addressTable.WidthPercentage / 100f);
            float addressXPos = document.PageSize.Width - document.RightMargin - _addressTable.TotalWidth;
            float addressYPos = lineSeparatorY + 80; 
            _addressTable.WriteSelectedRows(0, -1, addressXPos, addressYPos, writer.DirectContent);
            PdfContentByte canvas = writer.DirectContent;
            canvas.SetColorStroke(BaseColor.BLACK);
            canvas.SetLineWidth(1.5f);
            canvas.MoveTo(document.LeftMargin, lineSeparatorY);
            canvas.LineTo(document.PageSize.Width - document.RightMargin, lineSeparatorY);
            canvas.Stroke();
            canvas.SetLineWidth(0.5f);
            float thinLineY = lineSeparatorY - 3; 
            canvas.MoveTo(document.LeftMargin, thinLineY);
            canvas.LineTo(document.PageSize.Width - document.RightMargin, thinLineY);
            canvas.Stroke();
        }
        public override void OnEndPage(PdfWriter writer, Document document)
        {
            base.OnEndPage(writer, document);
            var fontNota = new Font(fontFooter.BaseFont, 7, Font.ITALIC, BaseColor.DARK_GRAY);
            var noteText = "*) NB: Apabila yang bersangkutan masuk kerja lewat dari batas tanggal cuti maka gaji akan dipotong dan jika tidak masuk 3 hari berturut-turut setelah tanggal cuti maka Saudara kami anggap mengundurkan diri. (Apabila masih sakit keras atau hal tertentu harap dikonfirmasikan dalam masa cuti)";
            var noteParagraph = new Paragraph(noteText, fontNota);
            var noteTable = new PdfPTable(1)
            {
                TotalWidth = document.PageSize.Width - document.LeftMargin - document.RightMargin,
                LockedWidth = true
            };
            var noteCell = new PdfPCell(noteParagraph)
            {
                Border = Rectangle.NO_BORDER,
                PaddingBottom = 5 
            };
            noteTable.AddCell(noteCell);
            noteTable.WriteSelectedRows(0, -1, document.LeftMargin, document.BottomMargin + 25, writer.DirectContent);
            var footerTable = new PdfPTable(2) { TotalWidth = document.PageSize.Width - document.LeftMargin - document.RightMargin, LockedWidth = true };
            var leftCell = new PdfPCell(new Phrase("F-GE-03-11 Rev. B\nForm Originator: Miswaty", fontFooter)) { Border = Rectangle.NO_BORDER };
            var rightCell = new PdfPCell(new Phrase("Form Effective Date: 01 Jul 21", fontFooter)) { Border = Rectangle.NO_BORDER, HorizontalAlignment = Element.ALIGN_RIGHT };
            footerTable.AddCell(leftCell);
            footerTable.AddCell(rightCell);
            footerTable.WriteSelectedRows(0, -1, document.LeftMargin, document.BottomMargin - 10, writer.DirectContent);
            var canvas = writer.DirectContent;
            canvas.MoveTo(document.LeftMargin, document.BottomMargin - 5);
            canvas.LineTo(document.PageSize.Width - document.RightMargin, document.BottomMargin - 5);
            canvas.Stroke();
        }
    }
}