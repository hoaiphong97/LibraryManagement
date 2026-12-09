using System.Text;
using LibraryManagement.Data;
using LibraryManagement.DTOs;
using LibraryManagement.Exceptions;
using LibraryManagement.Services.Interfaces;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Services.Implementations
{
    public class DatabaseRestoreService : IDatabaseRestoreService
    {
        private const int BackupsToKeep = 5;
        private static readonly string[] RequiredTables = { "__EFMigrationsHistory", "Categories", "Series", "Books" };
        private static readonly byte[] SqliteHeader = Encoding.ASCII.GetBytes("SQLite format 3\0");

        // Chỉ cho một lần khôi phục chạy tại một thời điểm
        private static readonly SemaphoreSlim Gate = new(1, 1);

        private readonly BookDbContext _context;
        private readonly ILogger<DatabaseRestoreService> _logger;

        public DatabaseRestoreService(BookDbContext context, ILogger<DatabaseRestoreService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<DatabaseRestoreResultDto> RestoreAsync(Stream upload, CancellationToken cancellationToken)
        {
            var livePath = GetLiveDatabasePath();
            var directory = Path.GetDirectoryName(livePath)!;
            var tempPath = Path.Combine(directory, $"upload-{Guid.NewGuid():N}.tmp");

            await Gate.WaitAsync(cancellationToken);
            try
            {
                await using (var file = File.Create(tempPath))
                {
                    await upload.CopyToAsync(file, cancellationToken);
                }

                EnsureSqliteFile(tempPath);

                using var source = Open(tempPath);
                var result = ValidateAndCount(source);

                var backupDirectory = Path.Combine(directory, "backups");
                Directory.CreateDirectory(backupDirectory);
                var backupName = $"books-{DateTime.UtcNow:yyyyMMdd-HHmmss}.db";
                var backupPath = Path.Combine(backupDirectory, backupName);

                // Dùng backup API của SQLite: sao chép an toàn ngay cả khi app đang chạy
                SqliteConnection.ClearAllPools();
                using (var live = Open(livePath))
                {
                    using (var backup = Open(backupPath))
                    {
                        live.BackupDatabase(backup);
                    }
                    source.BackupDatabase(live);
                }
                SqliteConnection.ClearAllPools();

                try
                {
                    // File từ bản app cũ hơn sẽ được nâng cấp schema tại đây
                    await _context.Database.MigrateAsync(CancellationToken.None);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Nâng cấp schema thất bại, khôi phục lại dữ liệu cũ từ {Backup}", backupName);
                    SqliteConnection.ClearAllPools();
                    using (var backup = Open(backupPath))
                    using (var live = Open(livePath))
                    {
                        backup.BackupDatabase(live);
                    }
                    SqliteConnection.ClearAllPools();
                    throw new BadRequestException("Không áp dụng được file này, dữ liệu cũ đã được giữ nguyên: " + ex.Message);
                }

                PruneBackups(backupDirectory);

                result.BackupFile = backupName;
                _logger.LogInformation("Đã khôi phục database: {Series} bộ, {Books} tập. Bản cũ lưu tại {Backup}",
                    result.SeriesCount, result.BookCount, backupName);
                return result;
            }
            finally
            {
                foreach (var suffix in new[] { "", "-wal", "-shm" })
                {
                    try { File.Delete(tempPath + suffix); } catch (IOException) { }
                }
                Gate.Release();
            }
        }

        private string GetLiveDatabasePath()
        {
            var connectionString = _context.Database.GetConnectionString()
                ?? throw new InvalidOperationException("Không tìm thấy connection string của database.");
            return Path.GetFullPath(new SqliteConnectionStringBuilder(connectionString).DataSource);
        }

        private static SqliteConnection Open(string path)
        {
            var connection = new SqliteConnection(new SqliteConnectionStringBuilder
            {
                DataSource = path,
                Pooling = false
            }.ConnectionString);
            connection.Open();
            return connection;
        }

        private static void EnsureSqliteFile(string path)
        {
            var header = new byte[SqliteHeader.Length];
            using var file = File.OpenRead(path);
            var read = file.Read(header, 0, header.Length);
            if (read != SqliteHeader.Length || !header.AsSpan().SequenceEqual(SqliteHeader))
                throw new BadRequestException("File không phải database SQLite. Hãy chọn đúng file books.db.");
        }

        private DatabaseRestoreResultDto ValidateAndCount(SqliteConnection source)
        {
            try
            {
                var integrity = Scalar(source, "PRAGMA integrity_check")?.ToString();
                if (!string.Equals(integrity, "ok", StringComparison.OrdinalIgnoreCase))
                    throw new BadRequestException("File books.db bị hỏng, không thể dùng.");

                var tables = Column(source, "SELECT name FROM sqlite_master WHERE type = 'table'");
                var missing = RequiredTables.Where(t => !tables.Contains(t, StringComparer.OrdinalIgnoreCase)).ToList();
                if (missing.Count > 0)
                    throw new BadRequestException("File không phải database của Tủ Sách (thiếu bảng " + string.Join(", ", missing) + ").");

                var known = _context.Database.GetMigrations().ToHashSet();
                var unknown = Column(source, "SELECT MigrationId FROM \"__EFMigrationsHistory\"")
                    .Where(id => !known.Contains(id)).ToList();
                if (unknown.Count > 0)
                    throw new BadRequestException("File books.db được tạo bởi bản app mới hơn bản đang chạy. Hãy cập nhật app trước.");

                return new DatabaseRestoreResultDto
                {
                    SeriesCount = Convert.ToInt64(Scalar(source, "SELECT COUNT(*) FROM \"Series\"")),
                    BookCount = Convert.ToInt64(Scalar(source, "SELECT COUNT(*) FROM \"Books\"")),
                    CategoryCount = Convert.ToInt64(Scalar(source, "SELECT COUNT(*) FROM \"Categories\""))
                };
            }
            catch (SqliteException ex)
            {
                throw new BadRequestException("Không đọc được file books.db: " + ex.Message);
            }
        }

        private static object? Scalar(SqliteConnection connection, string sql)
        {
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            return command.ExecuteScalar();
        }

        private static List<string> Column(SqliteConnection connection, string sql)
        {
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            using var reader = command.ExecuteReader();
            var values = new List<string>();
            while (reader.Read())
            {
                values.Add(reader.GetString(0));
            }
            return values;
        }

        private static void PruneBackups(string backupDirectory)
        {
            var old = new DirectoryInfo(backupDirectory)
                .GetFiles("books-*.db")
                .OrderByDescending(f => f.Name)
                .Skip(BackupsToKeep);
            foreach (var file in old)
            {
                try { file.Delete(); } catch (IOException) { }
            }
        }
    }
}
