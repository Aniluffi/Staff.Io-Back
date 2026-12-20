namespace Client.Files.IService.Models.Request
{
    public class B2DeleteFileVersionRequest
    {
        /// <summary>
        /// номер файла
        /// </summary>
        public string fileId { get; set; }

        /// <summary>
        /// название файла
        /// </summary>
        public string fileName { get; set; }

        public B2DeleteFileVersionRequest(string fileId, string fileName)
        {
            this.fileId = fileId;
            this.fileName = fileName;
        }
    }
}
