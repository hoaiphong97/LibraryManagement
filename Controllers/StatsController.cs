using LibraryManagement.DTOs;
using LibraryManagement.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Controllers
{
    [ApiController]
    [Route("api/stats")]
    public class StatsController : ControllerBase
    {
        private readonly IStatsService _statsService;

        public StatsController(IStatsService statsService)
        {
            _statsService = statsService;
        }

        /// <summary>Thống kê theo tháng của một năm; bỏ trống year = năm nay.</summary>
        [HttpGet]
        public async Task<ActionResult<StatsDto>> GetStats([FromQuery] int? year)
        {
            return Ok(await _statsService.GetYearStatsAsync(year));
        }
    }
}
