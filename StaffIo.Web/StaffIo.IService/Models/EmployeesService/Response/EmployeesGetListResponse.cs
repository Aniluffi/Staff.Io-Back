using StaffIo.IService.Models.EmployeesService;

namespace StaffIo.IService.Models.EmployeesService.Response
{
    public class EmployeesGetListResponse
    {
        /// <summary>
        /// список пользователей
        /// </summary>
        public List<EmployeeListItem> Items { get; set; }
    }
}
