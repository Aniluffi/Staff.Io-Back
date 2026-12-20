namespace StaffIo.IService.Models.AdminService
{
    public class FotoItem
    {
        public string Name { get; set; }

        public string Base64 { get; set; }

        public FotoItem()
        {
            this.Name = string.Empty;
            this.Base64 = string.Empty;
        }

        public FotoItem(string name, string base64)
        {
            this.Name = name;
            this.Base64 = base64;
        }
    }
}
