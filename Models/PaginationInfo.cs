using System;
namespace EmployeeManagementApp.Models
{
    public class PaginationInfo
    {
        public int TotalItems { get; }
        public int CurrentPage { get; }
        public int TotalPages { get; }
        public PaginationInfo(int totalItems, int currentPage, int pageSize)
        {
            if (pageSize <= 0) pageSize = 1;
            TotalItems = totalItems;
            CurrentPage = currentPage;
            TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
        }
    }
}