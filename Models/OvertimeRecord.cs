using static System.Runtime.InteropServices.JavaScript.JSType;

namespace EmployeeManagementApp.Models
{
    public class OvertimeRecord
    {
        public string BadgeNo { get; set; } = "";
        public string FullName { get; set; } = "";
        public string Position { get; set; } = "";
        public string FromTime { get; set; } = "";
        public string UntilTime { get; set; } = "";
        public string Hours { get; set; } = "";
        public string ProjectNumber { get; set; } = "";
        public string ProjectName { get; set; } = "";
        public string LotSize { get; set; } = "";
        public string SONumber { get; set; } = "";
        public string TargetUPH { get; set; } = "";
        public string Reason { get; set; } = "";
        public string TotalOvertime { get; set; } = "";
        public int ClassificationCode { get; set; }
    }
}