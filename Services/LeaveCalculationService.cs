using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using EmployeeManagementApp.Data;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagementApp.Services
{
    public interface ILeaveCalculationService
    {
        Task<decimal> CalculateBusinessDaysAsync(DateTime startDate, DateTime endDate);
    }

    public class LeaveCalculationService : ILeaveCalculationService
    {
        private readonly ApplicationDbContext _context;

        public LeaveCalculationService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<decimal> CalculateBusinessDaysAsync(DateTime startDate, DateTime endDate)
        {
            if (startDate > endDate)
            {
                return 0;
            }
            var publicHolidays = await _context.PublicHolidays
                .Where(h => h.HolidayDate >= startDate.Date && h.HolidayDate <= endDate.Date)
                .Select(h => h.HolidayDate.Date)
                .ToListAsync();

            decimal businessDays = 0;
            DateTime currentDate = startDate;

            while (currentDate <= endDate)
            {
                if (currentDate.DayOfWeek != DayOfWeek.Sunday && !publicHolidays.Contains(currentDate.Date))
                {
                    businessDays++;
                }
                currentDate = currentDate.AddDays(1);
            }

            return businessDays;
        }
    }
}