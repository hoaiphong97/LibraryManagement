namespace LibraryManagement.DTOs
{
    /// <summary>Số liệu của một tháng (hoặc tổng cả năm).</summary>
    public class StatsPeriodDto
    {
        /// <summary>1-12; 0 nghĩa là tổng cả năm.</summary>
        public int Month { get; set; }

        // Đếm theo tập
        public int BooksBought { get; set; }
        public int ComicsBought { get; set; }
        public int BooksRead { get; set; }
        public int ComicsRead { get; set; }

        /// <summary>Tiền đã chi, đơn vị đồng.</summary>
        public long Spent { get; set; }
    }

    public class StatsDto
    {
        public int Year { get; set; }

        /// <summary>Tháng hiện tại (theo giờ Việt Nam) nếu Year là năm nay, ngược lại là 0.</summary>
        public int CurrentMonth { get; set; }

        /// <summary>Các năm có dữ liệu, luôn gồm năm nay.</summary>
        public List<int> AvailableYears { get; set; } = new();

        public List<StatsPeriodDto> Months { get; set; } = new();
        public StatsPeriodDto Total { get; set; } = new();
    }
}
