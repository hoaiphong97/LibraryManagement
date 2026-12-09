using LibraryManagement.DTOs;

namespace LibraryManagement.Services.Interfaces
{
    public interface IDatabaseRestoreService
    {
        /// <summary>
        /// Thay toàn bộ dữ liệu của app bằng nội dung file books.db được tải lên.
        /// Dữ liệu cũ được sao lưu trước khi thay.
        /// </summary>
        Task<DatabaseRestoreResultDto> RestoreAsync(Stream upload, CancellationToken cancellationToken);
    }
}
