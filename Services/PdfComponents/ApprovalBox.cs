using EmployeeManagementApp.Models;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using System;
namespace EmployeeManagementApp.Services.PdfComponents
{
    public class ApprovalBox : IComponent
    {
        private readonly string _title;
        private readonly Employee? _approver;
        private readonly DateTime? _approvalDate;
        private readonly bool _stampExists;
        private readonly string _stampPath;
        public ApprovalBox(string title, Employee? approver, DateTime? approvalDate, bool stampExists, string stampPath)
        {
            _title = title;
            _approver = approver;
            _approvalDate = approvalDate;
            _stampExists = stampExists;
            _stampPath = stampPath;
        }
        public void Compose(IContainer container)
        {
            container.Column(column =>
            {
                column.Spacing(2);
                column.Item().BorderBottom(1).Padding(2).AlignCenter().Text(_title).SemiBold().FontSize(9);
                var contentCell = column.Item().Height(70).Padding(4);
                if (_approver != null && _approvalDate.HasValue && _stampExists)
                {
                    contentCell.Column(col =>
                    {
                        col.Item().AlignCenter().Image(_stampPath).FitHeight();
                        col.Item().AlignCenter().Text(_approver.FullName).FontSize(9);
                        col.Item().AlignCenter().Text(_approvalDate.Value.ToString("dd-MMM-yyyy")).FontSize(8);
                    });
                }
            });
        }
    }
}