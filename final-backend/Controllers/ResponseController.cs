using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FeedBackApp.DTOs;
using FeedBackApp.Exceptions;
using FeedBackApp.Interfaces;

namespace FeedBackApp.Controllers
{
    [ApiController]
    [Route("api/surveys")]
    public class ResponseController : ControllerBase
    {
        private readonly IResponseService _responseService;
        private readonly ILogger<ResponseController> _logger;

        public ResponseController(IResponseService responseService, ILogger<ResponseController> logger)
        {
            _responseService = responseService;
            _logger = logger;
        }

        [HttpPost("{publicToken}/responses")]
        [AllowAnonymous]
        public async Task<ActionResult<ResponseListDto>> Submit(Guid publicToken, [FromBody] SubmitResponseDto dto)
        {
            try
            {
                int? userId = null;
                if (User.Identity?.IsAuthenticated == true)
                {
                    var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
                    if (!string.IsNullOrEmpty(userIdValue) && int.TryParse(userIdValue, out var parsedId))
                        userId = parsedId;
                }

                var result = await _responseService.SubmitAsync(publicToken, dto, userId);
                return Ok(result);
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
            catch (ConflictException ex)
            {
                return Conflict(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error submitting response for token {Token}", publicToken);
                return StatusCode(500, new { message = "An unexpected error occurred." });
            }
        }

        [HttpGet("{surveyId}/responses")]
        [Authorize(Roles = "Admin,Creator")]
        public async Task<ActionResult<PaginatedResult<ResponseListDto>>> GetResponses(int surveyId, [FromQuery] PaginationParams pagination)
        {
            try
            {
                var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(userIdValue) || !int.TryParse(userIdValue, out var userId))
                    return Unauthorized(new { message = "Invalid or missing user identity." });

                var role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
                var result = await _responseService.GetResponsesAsync(surveyId, pagination, userId, role);
                return Ok(result);
            }
            catch (NotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (ForbiddenException ex)
            {
                return StatusCode(403, new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error fetching responses for survey {SurveyId}", surveyId);
                return StatusCode(500, new { message = "An unexpected error occurred." });
            }
        }
    }
}
