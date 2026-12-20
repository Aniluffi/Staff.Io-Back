namespace StaffIo.IService.Models.AdminService.Response
{
    public class AdminAccessCanManageResponse
    {
        public bool CurrentAccess { get; set; }

        public AdminAccessCanManageResponse(bool currentAccess)
        {
            CurrentAccess = currentAccess;
        }
    }
}
