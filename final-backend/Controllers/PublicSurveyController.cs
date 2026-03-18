using Microsoft.AspNetCore.Mvc;
using FeedBackApp.DTOs;
using FeedBackApp.Exceptions;
using FeedBackApp.Interfaces;

namespace FeedBackApp.Controllers
{
    [ApiController]
    [Route("survey")]
    public class PublicSurveyController : ControllerBase
    {
        private readonly ISurveyService _surveyService;
        private readonly ILogger<PublicSurveyController> _logger;

        public PublicSurveyController(ISurveyService surveyService, ILogger<PublicSurveyController> logger)
        {
            _surveyService = surveyService;
            _logger = logger;
        }

        [HttpGet("{publicToken}")]
        public async Task<ActionResult<PublicSurveyDto>> GetByPublicToken(Guid publicToken)
        {
            try
            {
                var result = await _surveyService.GetByPublicTokenAsync(publicToken);
                return Ok(result);
            }
            catch (NotFoundException ex)
            {
                _logger.LogInformation("Public survey not found: {Token} — {Message}", publicToken, ex.Message);
                return NotFound(new { message = ex.Message });
            }
            catch (BadRequestException ex)
            {
                // Covers: expired, not started, inactive surveys
                _logger.LogInformation("Public survey unavailable: {Token} — {Message}", publicToken, ex.Message);
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error fetching public survey token {Token}", publicToken);
                return StatusCode(500, new { message = "An unexpected error occurred." });
            }
        }
    }
}
