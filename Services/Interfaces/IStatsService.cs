using LibraryManagement.DTOs;

namespace LibraryManagement.Services.Interfaces
{
    public interface IStatsService
    {
        /// <summary>Thống kê sách mua, sách đọc và tiền chi theo từng tháng của một năm.</summary>
        Task<StatsDto> GetYearStatsAsync(int? year);
    }
}
