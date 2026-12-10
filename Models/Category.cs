namespace LibraryManagement.Models
{
    public class Category
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int? ParentId { get; set; }
        public string? Description { get; set; }

        /// <summary>true = truyện tranh (manga...), false = sách chữ. Dùng để tách thống kê.</summary>
        public bool IsComic { get; set; }

        // Navigation properties
        public Category? ParentCategory { get; set; }
        public ICollection<Category> SubCategories { get; set; } = new List<Category>();
        public ICollection<Book> Books { get; set; } = new List<Book>();
    }
}
