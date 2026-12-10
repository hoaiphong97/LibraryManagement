using AutoMapper;
using LibraryManagement.Data;
using LibraryManagement.DTOs;
using LibraryManagement.Exceptions;
using LibraryManagement.Models;
using LibraryManagement.Repositories.Interfaces;
using LibraryManagement.Services.Interfaces;

namespace LibraryManagement.Services.Implementations
{
    public class SeriesService : ISeriesService
    {
        private readonly ISeriesRepository _seriesRepository;
        private readonly IBookRepository _bookRepository;
        private readonly IMapper _mapper;
        private readonly BookDbContext _context;

        public SeriesService(ISeriesRepository seriesRepository, IBookRepository bookRepository, IMapper mapper, BookDbContext context)
        {
            _context = context;
            _seriesRepository = seriesRepository;
            _bookRepository = bookRepository;
            _mapper = mapper;
        }

        public async Task<IEnumerable<SeriesDto>> GetAllSeriesAsync(string? search)
        {
            var series = await _seriesRepository.SearchSeriesAsync(search);
            return _mapper.Map<IEnumerable<SeriesDto>>(series);
        }

        public async Task<SeriesDto> GetSeriesByIdAsync(int id)
        {
            var series = await _seriesRepository.GetSeriesWithBooksAsync(id);

            if (series == null)
                throw new NotFoundException($"Không tìm thấy bộ sách với ID {id}");

            return _mapper.Map<SeriesDto>(series);
        }

        public async Task<SeriesDto> CreateSeriesAsync(CreateSeriesDto dto)
        {
            if (dto.TotalVolumes < 1)
                throw new BadRequestException("Số tập phải >= 1");

            if (dto.OwnedVolumeNumbers.Any(v => v < 1 || v > dto.TotalVolumes))
                throw new BadRequestException($"Số tập đã có phải từ 1 đến {dto.TotalVolumes}");

            if (dto.Price is < 0)
                throw new BadRequestException("Giá tiền không được âm");

            var now = DateTime.UtcNow;
            var series = _mapper.Map<Series>(dto);
            if (series.ReadingStatus == ReadingStatus.Completed)
                series.CompletedAt = now;
            var createdSeries = await _seriesRepository.AddAsync(series);

            // Tạo Book record cho mỗi tập đã đánh dấu là có
            foreach (var volumeNumber in dto.OwnedVolumeNumbers.Distinct().OrderBy(v => v))
            {
                var book = new Book
                {
                    Title = dto.TotalVolumes == 1
                        ? dto.Name
                        : $"{dto.Name} - Tập {volumeNumber}",
                    Author = dto.Author,
                    CategoryId = dto.CategoryId,
                    SeriesId = createdSeries.Id,
                    VolumeNumber = volumeNumber,
                    Edition = BookEdition.Standard,
                    ReadingStatus = ReadingStatus.NotStarted,
                    PurchaseDate = now,
                    CreatedAt = now,
                    UpdatedAt = now
                };
                await _bookRepository.AddAsync(book);
            }

            if (dto.Price is > 0)
            {
                _context.Expenses.Add(new Expense { Amount = dto.Price.Value, SpentAt = now, SeriesId = createdSeries.Id });
                await _context.SaveChangesAsync();
            }

            return await GetSeriesByIdAsync(createdSeries.Id);
        }

        public async Task ToggleVolumeAsync(int seriesId, ToggleVolumeDto dto)
        {
            var series = await _seriesRepository.GetSeriesWithBooksAsync(seriesId)
                ?? throw new NotFoundException($"Không tìm thấy bộ sách {seriesId}");

            if (dto.VolumeNumber < 1 || dto.VolumeNumber > series.TotalVolumes)
                throw new BadRequestException($"Tập phải từ 1 đến {series.TotalVolumes}");

            var existingBook = series.Books
                .FirstOrDefault(b => b.VolumeNumber == dto.VolumeNumber && b.Edition == dto.Edition);

            if (existingBook != null)
            {
                // Khoản chi gắn với tập này (nếu có) được xoá theo nhờ khoá ngoại cascade
                await _bookRepository.DeleteAsync(existingBook);
            }
            else
            {
                if (dto.Price is < 0)
                    throw new BadRequestException("Giá tiền không được âm");

                var now = DateTime.UtcNow;
                var firstBook = series.Books.FirstOrDefault();
                var categoryId = series.CategoryId ?? firstBook?.CategoryId ?? 1;
                var book = new Book
                {
                    Title = series.TotalVolumes == 1
                        ? series.Name
                        : $"{series.Name} - Tập {dto.VolumeNumber}",
                    Author = series.Author,
                    CategoryId = categoryId,
                    SeriesId = seriesId,
                    VolumeNumber = dto.VolumeNumber,
                    Edition = dto.Edition,
                    ReadingStatus = ReadingStatus.NotStarted,
                    PurchaseDate = now,
                    CreatedAt = now,
                    UpdatedAt = now
                };
                var createdBook = await _bookRepository.AddAsync(book);

                if (dto.Price is > 0)
                {
                    _context.Expenses.Add(new Expense { Amount = dto.Price.Value, SpentAt = now, SeriesId = seriesId, BookId = createdBook.Id });
                    await _context.SaveChangesAsync();
                }
            }
        }

        public async Task UpdateSeriesAsync(int id, UpdateSeriesDto dto)
        {
            var series = await _seriesRepository.GetByIdAsync(id);

            if (series == null)
                throw new NotFoundException($"Không tìm thấy bộ sách với ID {id}");

            var wasCompleted = series.ReadingStatus == ReadingStatus.Completed;
            _mapper.Map(dto, series);

            // Ghi lại ngày đọc xong khi vừa chuyển sang "Đã đọc"; bỏ ngày đó khi chuyển về trạng thái khác
            if (series.ReadingStatus == ReadingStatus.Completed && !wasCompleted)
                series.CompletedAt = DateTime.UtcNow;
            else if (series.ReadingStatus != ReadingStatus.Completed)
                series.CompletedAt = null;

            await _seriesRepository.UpdateAsync(series);
        }

        public async Task DeleteSeriesAsync(int id)
        {
            var series = await _seriesRepository.GetByIdAsync(id);

            if (series == null)
                throw new NotFoundException($"Không tìm thấy bộ sách với ID {id}");

            // Cascade delete tự động xóa Books liên quan (configured in DB)
            await _seriesRepository.DeleteAsync(series);
        }
    }
}
