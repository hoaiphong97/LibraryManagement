namespace LibraryManagement.Models
{
    /// <summary>
    /// Một khoản tiền chi mua sách. Mỗi lần nhập giá tiền (khi tạo bộ mới hoặc
    /// thêm tập mới) tạo ra một dòng, cộng vào tháng của ngày chi.
    /// </summary>
    public class Expense
    {
        public int Id { get; set; }

        /// <summary>Số tiền, đơn vị đồng.</summary>
        public long Amount { get; set; }

        public DateTime SpentAt { get; set; } = DateTime.UtcNow;

        // Gắn với bộ sách và (nếu có) đúng tập đã mua, để khi xoá bộ/tập
        // thêm nhầm thì khoản chi cũng được xoá theo.
        public int? SeriesId { get; set; }
        public int? BookId { get; set; }

        public Series? Series { get; set; }
        public Book? Book { get; set; }
    }
}
