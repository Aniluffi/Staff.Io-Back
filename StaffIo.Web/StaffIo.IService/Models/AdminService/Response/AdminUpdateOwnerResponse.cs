namespace StaffIo.IService.Models.AdminService.Response
{
    public class AdminUpdateOwnerResponse
    {
        public string? Foto { get; set; }

        public string Name { get; set; }

        public AdminUpdateOwnerResponse(string? foto, string name)
        {
            Foto = foto;
            Name = name;
        }
    }
}
