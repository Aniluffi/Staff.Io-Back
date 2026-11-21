using Client.Files.IService.Models.Response;
using Microsoft.AspNetCore.Mvc;
using StaffIo.IService;
using StaffIo.IService.Models.ExpensesService.Response;
using StaffIo.Service;
using StaffIo.Web.Common;

namespace StaffIo.Web.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class FileController : BaseRestController
    {
        private readonly IFileB2InternalService _fileB2InternalService;

        public FileController(IFileB2InternalService fileB2InternalService)
        {
            _fileB2InternalService = fileB2InternalService;
        }

        /// <summary>
        /// Получение расходов на зарплаты сотрудников
        /// </summary>
        /// <returns></returns>
        [HttpGet("Get")]
        public async Task<B2DownloadFileByIdResponse> GetFileById(Guid fileId)
        {
            var userId = UserId.HasValue ? UserId.Value : throw new Exception("Пользователь не авторизован");

            return await _fileB2InternalService.DownoloadFoto(fileId);
        }
    }
}
