using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FeedBackApp.Exceptions;
using FeedBackApp.Interfaces;

namespace FeedBackApp.Controllers
{
    [ApiController]
    [Route("api/surveys/{surveyId}/export")]
    [Authorize(Roles = "Admin,Creator")]
    public class ExportController : ControllerBase
    {
        private readonly IExportService _exportService;
        private readonly ILogger<ExportController> _logger;

        public ExportController(IExportService exportService, ILogger<ExportController> logger)
        {
            _exportService = exportService;
            _logger = logger;
        }

        [HttpGet("csv")]
        public async Task<IActionResult> ExportCsv(int surveyId)
        {
            try
            {
                var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(userIdValue) || !int.TryParse(userIdValue, out var userId))
                    return Unauthorized(new { message = "Invalid or missing user identity." });

                var role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
                var csvBytes = await _exportService.ExportCsvAsync(surveyId, userId, role);
                return File(csvBytes, "text/csv", $"survey_{surveyId}_export.csv");
            }
            catch (NotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (BadRequestException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (ForbiddenException ex)
            {
                return StatusCode(403, new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error exporting CSV for survey {SurveyId}", surveyId);
                return StatusCode(500, new { message = "An unexpected error occurred." });
            }
        }
    }
}
