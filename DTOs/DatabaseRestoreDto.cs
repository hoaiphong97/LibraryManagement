namespace LibraryManagement.DTOs
{
    /// <summary>Số dòng của từng loại dữ liệu trong một database.</summary>
    public class DatabaseCountsDto
    {
        public long Series { get; set; }
        public long Books { get; set; }
        public long Categories { get; set; }
        public long PreOrders { get; set; }
        public long WishLists { get; set; }
    }

    /// <summary>Xem trước khi áp dụng: file tải lên so với dữ liệu đang có trên app.</summary>
    public class DatabasePreviewDto
    {
        public DatabaseCountsDto File { get; set; } = new();
        public DatabaseCountsDto Current { get; set; } = new();
    }

    public class DatabaseRestoreResultDto
    {
        /// <summary>Số lượng trong file tải lên.</summary>
        public DatabaseCountsDto File { get; set; } = new();

        /// <summary>Số lượng đếm lại trên app sau khi áp dụng.</summary>
        public DatabaseCountsDto After { get; set; } = new();

        /// <summary>true nếu số bộ sách, số tập, pre-order và wish list sau khi áp dụng khớp với file.</summary>
        public bool Matches { get; set; }

        /// <summary>Tên file sao lưu dữ liệu cũ, nằm trong thư mục backups cạnh database.</summary>
        public string BackupFile { get; set; } = string.Empty;
    }
}
