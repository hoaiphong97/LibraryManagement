using LibraryManagement.DTOs;
using LibraryManagement.Exceptions;
using LibraryManagement.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Controllers
{
    [ApiController]
    [Route("api/database")]
    public class DatabaseController : ControllerBase
    {
        private readonly IDatabaseRestoreService _restoreService;

        public DatabaseController(IDatabaseRestoreService restoreService)
        {
            _restoreService = restoreService;
        }

        /// <summary>Xem trước số lượng trong file books.db so với app, chưa thay đổi gì.</summary>
        [HttpPost("preview")]
        [RequestSizeLimit(50 * 1024 * 1024)] // 50MB
        public async Task<ActionResult<DatabasePreviewDto>> Preview(IFormFile? file, CancellationToken cancellationToken)
        {
            if (file == null || file.Length == 0)
                throw new BadRequestException("Vui lòng chọn file books.db");

            await using var stream = file.OpenReadStream();
            return Ok(await _restoreService.PreviewAsync(stream, cancellationToken));
        }

        /// <summary>Thay toàn bộ dữ liệu bằng file books.db tải lên.</summary>
        [HttpPost("restore")]
        [RequestSizeLimit(50 * 1024 * 1024)] // 50MB
        public async Task<ActionResult<DatabaseRestoreResultDto>> Restore(IFormFile? file, CancellationToken cancellationToken)
        {
            if (file == null || file.Length == 0)
                throw new BadRequestException("Vui lòng chọn file books.db");

            await using var stream = file.OpenReadStream();
            var result = await _restoreService.RestoreAsync(stream, cancellationToken);
            return Ok(result);
        }
    }
}
