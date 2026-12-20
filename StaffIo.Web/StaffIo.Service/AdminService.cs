using Client.Files.IService.Models.Request;
using Microsoft.EntityFrameworkCore;
using StaffIo.Data;
using StaffIo.Data.Enums;
using StaffIo.Data.JsonModels;
using StaffIo.Data.Models;
using StaffIo.IService;
using StaffIo.IService.Models.AdminService;
using StaffIo.IService.Models.AdminService.Request;
using StaffIo.IService.Models.AdminService.Response;
using StaffIo.Service.Extensions;

namespace StaffIo.Service
{
    public class AdminService : IAdminService
    {
        private DbContextOptions<DataContext> _options;
        private IFileB2InternalService _fileService;

        public AdminService(DbContextOptions<DataContext> options, IFileB2InternalService fileService)
        {
            _fileService = fileService;
            _options = options;
        }

        /// <summary>
        /// Удалить пользователя
        /// </summary>
        /// <returns></returns>
        public async Task<bool> Delete(AdminDeleteRequest request, Guid currentUserId)
        {
            await using var db = new DataContext(_options);

            if (!await db.Users.AnyAsync(c => (c.Id == currentUserId && c.TypeRole == EnumUserRole.Admin && (c.AccessCanManage ?? false)) || c.TypeRole == EnumUserRole.Owner && c.Id == currentUserId))
            {
                throw new Exception("Нет доступа для уврльнения.");
            }

            // Проверка, что пользователь доступен текущему
            var getAccessUserIds = await GetAccessUserIds(db, new List<Guid> { currentUserId });

            var checkAccess = getAccessUserIds.Contains(request.UserId);

            if (!checkAccess)
                throw new Exception("Нет доступа для удаления данного пользователя");

            var user = await db.Users.Where(c => c.OwnerId.HasValue && c.Id != currentUserId && c.Id == request.UserId)
                .FirstOrDefaultAsync();

            if (user == null)
                throw new Exception("Пользователь не найден");

            if (user.TypeRole == Data.Enums.EnumUserRole.Employee)
            {
                user.DateDeleted = DateTime.UtcNow;
                user.Status = Data.Enums.EnumUserStatus.Deactivated;

                await AddHistory(db, new History(currentUserId, user.Id, EnumTypeHistory.Deleted, new JsonHistoryValue(value: null)));
            }
            else
            {
                var getSubUsers = await db.Users
                    .Where(c => c.OwnerId.HasValue && c.OwnerId == request.UserId)
                    .ToListAsync();

                foreach (var subUser in getSubUsers)
                {
                    subUser.OwnerId = currentUserId;
                }

                db.Users.Remove(user);
            }

            await db.SaveChangesAsync();

            return true;
        }

        private async Task<List<Guid>> GetAccessUserIds(DataContext data, List<Guid> userIds)
        {
            var getUsersIds = await data.Users
                .Where(u => u.OwnerId.HasValue && userIds.Contains(u.OwnerId.Value))
                .Select(u => u.Id)
                .ToListAsync();

            if (getUsersIds.Count == 0)
                return getUsersIds;

            var getSubUsers = await GetAccessUserIds(data, getUsersIds);

            getUsersIds.AddRange(getSubUsers);

            return getUsersIds;
        }

        /// <summary>
        /// Добавить сотрудника
        /// </summary>
        /// <returns></returns>
        public async Task<bool> AddEmployee(AdminAddEmployeeRequest request, Guid currentUserId)
        {
            await using var db = new DataContext(_options);

            //проверка на права
            if (!await db.Users.AnyAsync(c => (c.Id == currentUserId && c.TypeRole == EnumUserRole.Admin && (c.AccessCanManage ?? false)) || c.TypeRole == EnumUserRole.Owner && c.Id == currentUserId))
            {
                throw new Exception("Нет доступа для принятия.");
            }

            if (!request.UserId.HasValue)
            {
                var userId = Guid.NewGuid();

                await db.Users.AddAsync(new User(userId, currentUserId, EnumUserRole.Employee, EnumUserStatus.Active, request.FirstName, request.LastName, request.MiddleName));

                await AddHistory(db, new History(currentUserId, userId, EnumTypeHistory.Add, new JsonHistoryValue(value: null)));
            }
            else
            {
                // Проверка, что пользователь доступен текущему
                var getAccessUserIds = await GetAccessUserIds(db, new List<Guid> { currentUserId });
                getAccessUserIds.Add(currentUserId);

                var checkAccess = getAccessUserIds.Contains(request.UserId.Value);

                if (!checkAccess)
                    throw new Exception("Нет доступа для удаления данного пользователя");

                //проверка на права
                if (!await db.Users.AnyAsync(c => (c.Id == currentUserId && c.TypeRole == EnumUserRole.Admin && (c.AccessCanManage ?? false)) || c.TypeRole == EnumUserRole.Owner))
                {
                    throw new Exception("Нет доступа для увольнения.");
                }

                var getAccount = await db.Users
                .FirstOrDefaultAsync(c => c.Id == request.UserId.Value);

                if (getAccount == null)
                    throw new Exception("Пользователь не найден");

                getAccount.Status = EnumUserStatus.Active;
                getAccount.DateDeleted = null;

                await AddHistory(db, new History(currentUserId, getAccount.Id, EnumTypeHistory.Add, new JsonHistoryValue(value: null)));
            }

            await db.SaveChangesAsync();
            return true;
        }

        /// <summary>
        /// Обновление прав доступа администратора на увольнение/принятия на работу сотрудников
        /// </summary>
        /// <returns></returns>
        public async Task<AdminAccessCanManageResponse> UpdateAccessCanManage(AdminAccessCanManageRequest request, Guid currentUserId)
        {
            await using var db = new DataContext(_options);

            //проверка на права
            if (!await db.Users.AnyAsync(c => c.Id == currentUserId && c.TypeRole == EnumUserRole.Owner))
            {
                throw new Exception("Нет доступа для выдачи прав увольнения/принятия.");
            }

            var admin = await db.Users
                .FirstOrDefaultAsync(c => c.Id == request.UserId);

            if (admin == null)
            {
                throw new Exception("Пользователь не найден.");
            }

            if (admin.TypeRole != EnumUserRole.Admin)
            {
                throw new Exception("Пользователь не является администратором.");
            }

            admin.AccessCanManage = !admin.AccessCanManage;

            await AddHistory(db, new History(currentUserId, request.UserId, EnumTypeHistory.ChengeAccessCanManage, new JsonHistoryValue(!admin.AccessCanManage)));

            await db.SaveChangesAsync();

            return new AdminAccessCanManageResponse(admin.AccessCanManage!.Value);
        }

        /// <summary>
        /// Обновить данные администратора/сотрудника
        /// </summary>
        /// <returns></returns>
        public async Task<AdminUpdateResponse> Update(AdminUpdateRequest request, Guid currentUserId)
        {
            await using var db = new DataContext(_options);

            // Проверка, что пользователь доступен текущему
            var getAccessUserIds = await GetAccessUserIds(db, new List<Guid> { currentUserId });
            getAccessUserIds.Add(currentUserId);

            var checkAccess = getAccessUserIds.Contains(request.UserId);

            if (!checkAccess)
                throw new Exception("Нет доступа к пользователю");

            var user = await db.Users
                .FirstOrDefaultAsync(c => c.Id == request.UserId);

            if (user == null)
                throw new Exception("Пользователь не найден");

            if (!string.IsNullOrWhiteSpace(request.FirstName) && user.FirstName != request.FirstName)
            {
                user.FirstName = request.FirstName;

                await AddHistory(db, new History(currentUserId, user.Id, EnumTypeHistory.ChangeFirstName, new JsonHistoryValue(value: request.FirstName)));
            }

            if (!string.IsNullOrWhiteSpace(request.LastName) && user.LastName != request.LastName)
            {
                user.LastName = request.LastName;

                await AddHistory(db, new History(currentUserId, user.Id, EnumTypeHistory.ChangeLastName, new JsonHistoryValue(value: request.LastName)));
            }

            if (!string.IsNullOrWhiteSpace(request.MiddleName) && user.MiddleName != request.MiddleName)
            {
                user.MiddleName = request.MiddleName;

                await AddHistory(db, new History(currentUserId, user.Id, EnumTypeHistory.ChangeMiddleName, new JsonHistoryValue(request.MiddleName)));
            }

            if (!string.IsNullOrWhiteSpace(request.Position) && user.Position != request.Position)
            {
                user.Position = request.Position;

                await AddHistory(db, new History(currentUserId, user.Id, EnumTypeHistory.ChangePosition, new JsonHistoryValue(value: request.Position)));
            }

            if (user.Salary != request.Salary)
            {
                user.Salary = request.Salary;

                await AddHistory(db, new History(currentUserId, user.Id, EnumTypeHistory.ChangeSalary, new JsonHistoryValue(value: Convert.ToString(request.Salary))));
            }

            if (request.WorkPlan != null && user.WorkPlan != request.WorkPlan)
            {
                user.WorkPlan = request.WorkPlan;

                await AddHistory(db, new History(currentUserId, user.Id, EnumTypeHistory.ChangeWorkPlan, new JsonHistoryValue(workPlan: request.WorkPlan)));
            }
            //удаление старых документов и добавление новых

            var getDocuments = await db.Fotos.Where(c => c.TypeFoto == EnumTypeFoto.Document).ToListAsync();

            var files = new List<string>();

            if (request.Documents.Count > 0)
            {
                foreach (var docoment in getDocuments)
                {
                    await _fileService.Delete(new Client.Files.IService.Models.Request.B2DeleteFileVersionRequest(docoment.FotoId, docoment.FotoUrl), docoment.Id);
                }

                foreach (var newDocument in request.Documents)
                {
                    var patch = await _fileService.Upload(new Client.Files.IService.Models.Request.B2UploadFileRequest(newDocument.Name, newDocument.Base64), request.UserId, EnumTypeFoto.Document, null);

                    files.Add(patch.GetUrl());
                }
            }

            var fotoUrl = await UpdateProfileFoto(db, request.UserId, currentUserId, request.UserFoto ?? new FotoItem());

            await db.SaveChangesAsync();

            return new AdminUpdateResponse(user, files, fotoUrl?.GetUrl());
        }

        /// <summary>
        /// Обновить данные владельца
        /// </summary>
        /// <returns></returns>
        public async Task<AdminUpdateOwnerResponse> UpdateOwner(AdminUpdateOwnerRequest request, Guid currentUserId)
        {
            await using var db = new DataContext(_options);

            var user = await db.Users
                .FirstOrDefaultAsync(c => c.Id == currentUserId && c.TypeRole == EnumUserRole.Owner);

            if (user == null)
                throw new Exception("Владелец не найден");

            user.FirstName = request.Name;

            var fotoUrl = await UpdateProfileFoto(db, currentUserId, currentUserId, request.Foto ?? new FotoItem());

            await db.SaveChangesAsync();

            return new AdminUpdateOwnerResponse(fotoUrl?.GetUrl(), user.FirstName);
        }

        /// <summary>
        /// Переместить сотрудника в другую организацию
        /// </summary>
        /// <returns></returns>
        public async Task<bool> Move(AdminMoveRequest request, Guid currentUserId)
        {
            await using var db = new DataContext(_options);

            request.OwnerId = request.OwnerId ?? currentUserId;

            // Проверка, что пользователь доступен текущему
            var getAccessUserIds = await GetAccessUserIds(db, new List<Guid> { currentUserId });
            getAccessUserIds.Add(currentUserId);

            var checkAccessUserId = getAccessUserIds.Contains(request.UserId);

            var checkAccessOwnerId = request.OwnerId.HasValue ? getAccessUserIds.Contains(request.UserId) : true;

            if (!checkAccessUserId || !checkAccessOwnerId)
                throw new Exception("Нет доступа к одному из пользователей пользователям");

            var checkOwnerRole = await db.Users.AnyAsync(c => c.Id == request.OwnerId && c.TypeRole != EnumUserRole.Employee);

            if (!checkOwnerRole)
                throw new Exception("Невозможно переместить пользователя к сотруднику.");

            if (!await CheckCorrectMoveUser(db, request.OwnerId.Value, request.UserId))
            {
                throw new Exception("Вы не можете переместить сотрудника в его подчиненого.");
            }

            var user = await db.Users
                .FirstOrDefaultAsync(c => c.Id == request.UserId);

            if (user == null)
                throw new Exception("Пользователь не найден");

            user.OwnerId = request.OwnerId;

            if (user.OwnerId != request.OwnerId)
                await AddHistory(db, new History(currentUserId, user.Id, EnumTypeHistory.ChangeDepartment, new JsonHistoryValue(value: request.OwnerId.Value.ToString())));

            await db.SaveChangesAsync();

            return true;
        }

        private async Task<bool> CheckCorrectMoveUser(DataContext data, Guid userId, Guid ownerId)
        {
            var getUserIds = await data.Users.Where(c => c.OwnerId == ownerId)
                .Select(c => new
                {
                    c.Id,
                    c.OwnerId
                }).ToListAsync();

            bool response = true;

            foreach (var user in getUserIds)
            {
                if (user.Id == userId)
                    return false;

                response = await CheckCorrectMoveUser(data, userId, user.Id);
            }

            return response;
        }

        private async Task<bool> AddHistory(DataContext db, History history)
        {
            await db.Histories.AddAsync(history);

            return true;
        }

        /// <summary>
        ///  приватный метод для обновления фото профиля пользователя
        /// </summary>
        /// <returns></returns>
        private async Task<string?> UpdateProfileFoto(DataContext db, Guid userId, Guid createdUserId, FotoItem foto)
        {
            var getFoto = await db.Fotos.Where(c => c.UserId == userId && c.TypeFoto == EnumTypeFoto.Profile)
               .FirstOrDefaultAsync();

            //todo: странная проверка рушить проверки снизу, нужно проверить
            if (string.IsNullOrWhiteSpace(foto.Name) || string.IsNullOrWhiteSpace(foto.Base64))
                return getFoto?.FotoUrl ?? "";

            if (getFoto == null && foto != null)
            {
                getFoto = new Foto();

                getFoto.FotoUrl = await _fileService.Upload(new B2UploadFileRequest(foto.Base64, foto.Name), userId, EnumTypeFoto.Profile, null);
            }
            else if (getFoto != null)
            {
                getFoto.FotoUrl = await _fileService.Upload(new B2UploadFileRequest(foto.Base64, foto.Name), userId, EnumTypeFoto.Profile, getFoto.Id);
            }
            else if (foto == null && getFoto != null)
            {
                await _fileService.Delete(new B2DeleteFileVersionRequest(getFoto.FotoId, getFoto.FotoUrl), getFoto.Id);
            }

            if (foto != null)
                await AddHistory(db, new History(createdUserId, userId, EnumTypeHistory.ChangeFotoProfile, new JsonHistoryValue(value: getFoto?.FotoUrl)));

            return getFoto == null ? null : getFoto.FotoUrl;
        }
    }
}
