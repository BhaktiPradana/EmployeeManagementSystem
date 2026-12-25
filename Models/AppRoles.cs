using DocumentFormat.OpenXml.InkML;
using System.Collections.Generic;
using System.Linq;
namespace EmployeeManagementApp.Models
{
    public static class AppRoles
    {
        public const string OperationalManager = "Operational Manager";
        public const string VicePresident = "VicePresident";
        public const string HRManager = "HR Manager";
        public const string HRStaff = "HR Staff";
        public const string Staff = "Staff";
        public const string Clerk = "Clerk";
        public const string Supervisor = "Supervisor";
        public const string Engineer = "Engineer";
        public const string SeniorEngineer = "Senior Engineer";
        public const string Superintendent = "Superintendent";
        public const string TestEngineer = "Test Engineer";
        public const string EquipmentEngineer = "Equipment Engineer";
        public const string QualityEngineer = "Quality Engineer";
        public const string AsstManager = "AsstManager";
        public const string ProdManager = "Prod. Manager";
        public const string EngProcessManager = "Engineering Process Manager";
        public const string ExecutiveEngineer = "ExecutiveEngineer";
        public const string SeniorExecutive = "SeniorExecutive";
        public const string ManagerFacility = "Manager Facility";
        public const string AsstQAManager = "Asst QA Manager";
        public const string QAManager = "QA Manager";
        public const string AsstTestingManager = "Asst Testing Manager";
        public const string TestingManager = "Testing Manager";
        public const string AsstEquipmentManager = "Asst Equipment Manager";
        public const string EquipmentManager = "Equipment Manager";
        public const string AsstPlanningManager = "Asst Planning Manager";
        public const string AsstManagerProgram = "Asst Manager Program";
        public const string PlanningManager = "Planning Manager";
        public const string ManagerProgram = "Manager Program";
        public const string SnrProgramManager = "Senior Program Manager";
        public const string FacilityMember = "FacilityMember";
        public static readonly string[] SelfServiceUsers = {
            "Trainer", "Technician", "EngineeringAssistant", "AsstEngineer", "Engineer", EquipmentEngineer, TestEngineer, QualityEngineer,"SeniorEngineer", "ExecutiveEngineer", "SeniorExecutive", "Staff", FacilityMember, Clerk, HRStaff, "DCC", "AsstOfficer", "AssistantTechnician",
            "SeniorTechnician", "Inspector", "Supervisor", "Superintendent", "AsstManager","Leader", "Operator", HRStaff, HRManager
        };
        public static readonly string[] Employee = { "Operator","DCC", "AsstOfficer", "Trainer", "AssistantTechnician", "Technician", "SeniorTechnician", "EngineeringAssistant", "AsstEngineer", "Engineer", EquipmentEngineer, TestEngineer, "SeniorEngineer", "ExecutiveEngineer", "SeniorExecutive", "Leader", "FacilityMember", "Staff", Clerk, HRStaff };
        public static readonly string[] EngineeringSupervisorRoles = {"Engineer", TestEngineer, EquipmentEngineer, QualityEngineer, "SeniorEngineer", "ExecutiveEngineer", "SeniorExecutive" };
        public static readonly string[] SupervisorGroup = { Supervisor, Superintendent, ManagerFacility };
        public static readonly string[] EngineeringProcessNoTeamManagement = { "Engineer", "SeniorEngineer", ExecutiveEngineer, SeniorExecutive };
        public static readonly string[] ManagerGroup = { Superintendent, ExecutiveEngineer, SeniorExecutive, AsstManager, ProdManager, EngProcessManager, ManagerFacility, AsstQAManager, QAManager, AsstTestingManager, TestingManager, AsstEquipmentManager, EquipmentManager, HRManager, OperationalManager, VicePresident, PlanningManager, ManagerProgram, SnrProgramManager };
        public static readonly string[] HRGroup = { HRStaff, HRManager, Clerk };
        public static readonly string[] ProgramManagerGroup = {AsstManagerProgram, ManagerProgram, SnrProgramManager,PlanningManager,AsstPlanningManager};
        public static readonly string[] AvailabilityManagerRoles = { Superintendent, ExecutiveEngineer, SeniorExecutive, AsstManager, ProdManager, EngProcessManager, ManagerFacility, AsstQAManager, QAManager, AsstTestingManager, TestingManager, AsstEquipmentManager, EquipmentManager, HRManager, OperationalManager };
        public static readonly string[] ProductionDepartments = { "Production SMT", "Production BE", "Sub-Store" };
        public static readonly List<string> AllDepartments = new() { "Production SMT", "Production BE", "Sub-Store", "Engineering Process", "Facility", "Quality", "Testing", "Equipment", "Program/PPIC", "HR", "Operational", "Management" };
        public static readonly Dictionary<string, List<string>> DepartmentAccessByRole = new()
        {
            [AppRoles.Superintendent] = new() { "Production SMT", "Production BE", "Sub-Store" },
            [AppRoles.ProdManager] = new() { "Production SMT", "Production BE", "Sub-Store" },
            [AppRoles.ExecutiveEngineer] = new() { "Engineering Process", "Quality", "Testing", "Equipment" },
            [AppRoles.SeniorExecutive] = new() { "Engineering Process", "Quality", "Testing", "Equipment" },
            [AppRoles.AsstManager] = new() { "Engineering Process" },
            [AppRoles.EngProcessManager] = new() { "Engineering Process" },
            [AppRoles.AsstQAManager] = new() { "Quality" },
            [AppRoles.QAManager] = new() { "Quality" },
            [AppRoles.AsstTestingManager] = new() { "Testing" },
            [AppRoles.TestingManager] = new() { "Testing" },
            [AppRoles.AsstEquipmentManager] = new() { "Equipment" },
            [AppRoles.EquipmentManager] = new() { "Equipment" },
            [AppRoles.ManagerFacility] = new() { "Facility" },
            [AppRoles.AsstPlanningManager] = new() { "Program/PPIC" },
            [AppRoles.PlanningManager] = new() { "Program/PPIC" },
            [AppRoles.AsstManagerProgram] = new() { "Program/PPIC" },
            [AppRoles.ManagerProgram] = new() { "Program/PPIC" },
            [AppRoles.SnrProgramManager] = new() { "Program/PPIC" },
            [AppRoles.HRManager] = new() { "HR" },
            [AppRoles.OperationalManager] = AppRoles.AllDepartments.Where(d => d != "Management" && d != "HR").ToList(),
            [AppRoles.VicePresident] = AppRoles.AllDepartments.Where(d => d != "Management").ToList()
        };
        public static readonly Dictionary<string, List<string>> RolesByDepartment = new()
        {
            { "Production SMT", new() { "Operator", "Leader", Supervisor, Superintendent, ProdManager } },
            { "Production BE", new() { "Operator", "DataEntry", "Leader", Supervisor, Superintendent, ProdManager } },
            { "Sub-Store", new() { "Operator", "DataEntry", "Leader", Supervisor, Superintendent, ProdManager } },
            { "Engineering Process", new() { "Technician", "EngineeringAssistant", "AsstEngineer", "Engineer", "SeniorEngineer", "ExecutiveEngineer",SeniorExecutive, AsstManager, EngProcessManager } },
            { "Facility", new() { FacilityMember, ManagerFacility } },
            { "Quality", new() { "Inspector","DCC", "AsstOfficer", "Trainer", "Leader", "EngineeringAssistant", "AsstEngineer", "Engineer","SeniorEngineer", "ExecutiveEngineer", "SeniorExecutive","Technician", Supervisor, AsstQAManager, QAManager } },
            { "Testing", new() { "Operator", "Technician", "SeniorTechnician", "AsstEngineer", TestEngineer, "SeniorEngineer", "ExecutiveEngineer", "SeniorExecutive", AsstTestingManager, TestingManager } },
            { "Equipment", new() { "Operator", "AssistantTechnician","Technician", "SeniorTechnician", "EngineeringAssistant", "AsstEngineer",EquipmentEngineer, "SeniorEngineer", ExecutiveEngineer, SeniorExecutive, AsstEquipmentManager, EquipmentManager } },
            { "Program/PPIC", new() { Staff,AsstPlanningManager, AsstManagerProgram, PlanningManager, ManagerProgram, SnrProgramManager } },
            { "HR", new() { HRStaff, HRManager } },
            { "Operational", new() { Clerk } },
            { "Management", new() { OperationalManager, VicePresident, SnrProgramManager } } 
        };
        public static readonly Dictionary<string, Dictionary<string, List<string>>> DepartmentalSubordinateRoles = new()
        {
            {
                "Production SMT", new()
                {
                    { ProdManager, new() { "Operator", "Leader", Supervisor, Superintendent } },
                    { Superintendent, new() { "Operator", "Leader", Supervisor } },
                    { Supervisor, new() { "Operator", "Leader" } }
                }
            },
            {
                "Production BE", new()
                {
                    { ProdManager, new() { "Operator", "DataEntry", "Leader", Supervisor, Superintendent } },
                    { Superintendent, new() { "Operator", "DataEntry", "Leader", Supervisor} },
                    { Supervisor, new() { "Operator", "DataEntry", "Leader" } }
                }
            },
            {
                "Sub-Store", new()
                {
                    { ProdManager, new() { "Operator", "DataEntry", "Leader", Supervisor, Superintendent } },
                    { Superintendent, new() { "Operator", "DataEntry", "Leader", Supervisor } },
                    { Supervisor, new() { "Operator", "DataEntry", "Leader" } }
                }
            },
            {
                "Engineering Process", new()
                {
                    { EngProcessManager, new() { "Technician", "EngineeringAssistant", "AsstEngineer", "Engineer", "SeniorEngineer", ExecutiveEngineer, SeniorExecutive, AsstManager } },
                    { AsstManager, new() { "Technician", "EngineeringAssistant", "AsstEngineer", "Engineer", "SeniorEngineer", ExecutiveEngineer, SeniorExecutive } },
                    { SeniorExecutive, new() { "Technician", "EngineeringAssistant", "AsstEngineer", "Engineer", "SeniorEngineer", ExecutiveEngineer } },
                    { ExecutiveEngineer, new() { "Technician", "EngineeringAssistant", "AsstEngineer", "Engineer", "SeniorEngineer" } },
                    { "SeniorEngineer", new() { "Technician", "EngineeringAssistant", "AsstEngineer", "Engineer" } },
                    { "Engineer", new() { "Technician", "EngineeringAssistant", "AsstEngineer" } }
                }
            },
            {
                "Facility", new()
                {
                    { ManagerFacility, new() { FacilityMember } }
                }
            },
            {
                "Quality", new()
                {
                    { QAManager, new() { "Inspector", "DCC", "AsstOfficer", "Trainer", "Leader", "EngineeringAssistant", "AsstEngineer", "Engineer", "SeniorEngineer", ExecutiveEngineer, "SeniorExecutive", "Technician", Supervisor, AsstQAManager } },
                    { AsstQAManager, new() { "Inspector", "DCC", "AsstOfficer", "Trainer", "Leader", "EngineeringAssistant", "AsstEngineer", "Engineer", "SeniorEngineer", ExecutiveEngineer, "SeniorExecutive", "Technician", Supervisor } },
                    { Supervisor, new() { "Inspector", "DCC", "AsstOfficer", "Trainer", "Leader", "Technician" } },
                    { SeniorExecutive, new() { "Technician", "EngineeringAssistant", "AsstEngineer", "Engineer", "SeniorEngineer", ExecutiveEngineer } },
                    { ExecutiveEngineer, new() { "Technician", "EngineeringAssistant", "AsstEngineer", "Engineer", "SeniorEngineer" } },
                    { "SeniorEngineer", new() { "Technician", "EngineeringAssistant", "AsstEngineer", "Engineer" } },
                    { "Engineer", new() { "Technician", "EngineeringAssistant", "AsstEngineer" } }
                }
            },
            {
                "Testing", new()
                {
                    { TestingManager, new() { "Operator", "Technician", "SeniorTechnician", "AsstEngineer", TestEngineer, "SeniorEngineer", "ExecutiveEngineer", "SeniorExecutive", AsstTestingManager } },
                    { AsstTestingManager, new() { "Operator", "Technician", "SeniorTechnician", "AsstEngineer", TestEngineer, "SeniorEngineer", "ExecutiveEngineer", "SeniorExecutive" } },
                    { "SeniorExecutive", new() { "Operator", "Technician", "SeniorTechnician", "AsstEngineer", TestEngineer, "SeniorEngineer", "ExecutiveEngineer" } },
                    { "ExecutiveEngineer", new() { "Operator", "Technician", "SeniorTechnician", "AsstEngineer", TestEngineer, "SeniorEngineer" } },
                    { "SeniorEngineer", new() { "Operator", "Technician", "SeniorTechnician", "AsstEngineer", TestEngineer } },
                    { TestEngineer, new() { "Operator", "Technician", "SeniorTechnician", "AsstEngineer" } }
                }
            },
            {
                "Equipment", new()
                {
                    { EquipmentManager, new() { "Operator", "AssistantTechnician", "Technician", "SeniorTechnician", "EngineeringAssistant", "AsstEngineer", EquipmentEngineer, "SeniorEngineer", ExecutiveEngineer, SeniorExecutive, AsstEquipmentManager } },
                    { AsstEquipmentManager, new() { "Operator", "AssistantTechnician", "Technician", "SeniorTechnician", "EngineeringAssistant", "AsstEngineer", EquipmentEngineer, "SeniorEngineer", ExecutiveEngineer, SeniorExecutive } },
                    { SeniorExecutive, new() { "Operator", "AssistantTechnician", "Technician", "SeniorTechnician", "EngineeringAssistant", "AsstEngineer", EquipmentEngineer, "SeniorEngineer", ExecutiveEngineer } },
                    { ExecutiveEngineer, new() { "Operator", "AssistantTechnician", "Technician", "SeniorTechnician", "EngineeringAssistant", "AsstEngineer", EquipmentEngineer, "SeniorEngineer" } },
                    { "SeniorEngineer", new() { "Operator", "AssistantTechnician", "Technician", "SeniorTechnician", "EngineeringAssistant", "AsstEngineer", EquipmentEngineer } },
                    { EquipmentEngineer, new() { "Operator", "AssistantTechnician", "Technician", "SeniorTechnician", "EngineeringAssistant", "AsstEngineer" } }
                }
            },
            {
                "Program/PPIC", new()
                {
                    { SnrProgramManager, new() { Staff, AsstPlanningManager, AsstManagerProgram, PlanningManager, ManagerProgram } },
                    { ManagerProgram, new() { Staff, AsstManagerProgram } },
                    { PlanningManager, new() { Staff, AsstPlanningManager } }, 
                    { AsstManagerProgram, new() { Staff } },
                    { AsstPlanningManager, new() { Staff } },
                }
            }
        };
        public static readonly string[] TeamManagementRoles = SupervisorGroup.Concat(EngineeringSupervisorRoles).ToArray();
        public static readonly List<string> EngineerGroup = new()
        {
            TestEngineer,
            EquipmentEngineer,
            QualityEngineer,
            "Engineer",
            "SeniorEngineer",
            ExecutiveEngineer,
            SeniorExecutive
        };
        public static readonly string[] ManagerLeaveRequesters = {
            AsstManager,
            AsstTestingManager,
            AsstEquipmentManager,
            ProdManager,
            EngProcessManager,
            ManagerFacility,
            AsstQAManager,
            QAManager,
            TestingManager,
            EquipmentManager
        };
        public static readonly List<string> Shifts = new() { "1", "2", "3" };
        public static readonly List<string> OTClassifications = new()
        {
            "Rework", "Material Late", "Additional Project", "FA Run", "QA Support", "Eng. Support",
            "Repair and Maintenance", "Store / Planning Support", "Testing / Debuging",
            "Reporting / Admin", "Others (Please Specify)"
        };
    }
}