namespace LibraryManagement.DTOs
{
    public class DatabaseRestoreResultDto
    {
        public long SeriesCount { get; set; }
        public long BookCount { get; set; }
        public long CategoryCount { get; set; }

        /// <summary>Tên file sao lưu dữ liệu cũ, nằm trong thư mục backups cạnh database.</summary>
        public string BackupFile { get; set; } = string.Empty;
    }
}
