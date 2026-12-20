namespace Client.Files.IService.Models.Request
{
    public class B2UploadFileRequest
    {
        public string base64 { get; set; }
        public string fileName { get; set; }

        public B2UploadFileRequest(string base64, string fileName)
        {
            this.base64 = base64;
            this.fileName = fileName;
        }
    }
}
