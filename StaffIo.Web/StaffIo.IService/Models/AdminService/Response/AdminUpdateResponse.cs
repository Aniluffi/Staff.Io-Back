using StaffIo.Data.Enums;
using StaffIo.IService.Models.EmployeesService.Response;

namespace StaffIo.IService.Models.AdminService.Response
{
    public class AdminUpdateResponse : EmployeesGetDetailResponse
    {
        public AdminUpdateResponse(Data.Models.User user,List<string> documents, string? userFotoUrl) : base(user, documents, userFotoUrl)
        {
        }
    }
}
