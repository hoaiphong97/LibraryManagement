using LibraryManagement.Data;
using LibraryManagement.DTOs;
using LibraryManagement.Models;
using LibraryManagement.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Services.Implementations
{
    public class StatsService : IStatsService
    {
        // Ngày giờ lưu theo UTC; tháng/năm được tính theo giờ Việt Nam (UTC+7, không đổi giờ mùa hè)
        private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);

        private readonly BookDbContext _context;

        public StatsService(BookDbContext context)
        {
            _context = context;
        }

        public async Task<StatsDto> GetYearStatsAsync(int? year)
        {
            var now = ToLocal(DateTime.UtcNow);
            var targetYear = year ?? now.Year;

            // Sách mua: các tập có ngày mua (tập nhập từ trước khi có tính năng này không có ngày mua)
            var bought = await _context.Books
                .Where(b => b.PurchaseDate != null)
                .Select(b => new
                {
                    Date = b.PurchaseDate!.Value,
                    IsComic = b.Series.Category != null ? b.Series.Category.IsComic : b.Category.IsComic
                })
                .ToListAsync();

            // Sách đọc: các bộ được đánh dấu "Đã đọc" kể từ khi có tính năng này, đếm theo số tập đang có
            var read = await _context.Series
                .Where(s => s.CompletedAt != null && s.ReadingStatus == ReadingStatus.Completed)
                .Select(s => new
                {
                    Date = s.CompletedAt!.Value,
                    IsComic = s.Category != null && s.Category.IsComic,
                    Volumes = s.Books.Select(b => b.VolumeNumber).Distinct().Count()
                })
                .ToListAsync();

            var expenses = await _context.Expenses
                .Select(e => new { Date = e.SpentAt, e.Amount })
                .ToListAsync();

            var months = Enumerable.Range(1, 12).Select(m => new StatsPeriodDto { Month = m }).ToList();

            foreach (var item in bought)
            {
                var date = ToLocal(item.Date);
                if (date.Year != targetYear) continue;
                if (item.IsComic) months[date.Month - 1].ComicsBought++;
                else months[date.Month - 1].BooksBought++;
            }

            foreach (var item in read)
            {
                var date = ToLocal(item.Date);
                if (date.Year != targetYear) continue;
                var volumes = Math.Max(1, item.Volumes);
                if (item.IsComic) months[date.Month - 1].ComicsRead += volumes;
                else months[date.Month - 1].BooksRead += volumes;
            }

            foreach (var item in expenses)
            {
                var date = ToLocal(item.Date);
                if (date.Year != targetYear) continue;
                months[date.Month - 1].Spent += item.Amount;
            }

            var years = bought.Select(x => ToLocal(x.Date).Year)
                .Concat(read.Select(x => ToLocal(x.Date).Year))
                .Concat(expenses.Select(x => ToLocal(x.Date).Year))
                .Append(now.Year)
                .Append(targetYear)
                .Distinct()
                .OrderByDescending(y => y)
                .ToList();

            return new StatsDto
            {
                Year = targetYear,
                CurrentMonth = targetYear == now.Year ? now.Month : 0,
                AvailableYears = years,
                Months = months,
                Total = new StatsPeriodDto
                {
                    Month = 0,
                    BooksBought = months.Sum(m => m.BooksBought),
                    ComicsBought = months.Sum(m => m.ComicsBought),
                    BooksRead = months.Sum(m => m.BooksRead),
                    ComicsRead = months.Sum(m => m.ComicsRead),
                    Spent = months.Sum(m => m.Spent)
                }
            };
        }

        private static DateTime ToLocal(DateTime utc) => utc + VietnamOffset;
    }
}
