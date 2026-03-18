using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FeedBackApp.DTOs;
using FeedBackApp.Exceptions;
using FeedBackApp.Interfaces;

namespace FeedBackApp.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin,Creator")]
    public class SurveyController : ControllerBase
    {
        private readonly ISurveyService _surveyService;
        private readonly ILogger<SurveyController> _logger;

        public SurveyController(ISurveyService surveyService, ILogger<SurveyController> logger)
        {
            _surveyService = surveyService;
            _logger = logger;
        }

        [HttpPost]
        public async Task<ActionResult<SurveyResponseDto>> Create([FromBody] CreateSurveyDto dto)
        {
            try
            {
                var userId = GetUserId();
                var result = await _surveyService.CreateAsync(dto, userId);
                return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
            }
            catch (BadRequestException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error creating survey");
                return StatusCode(500, new { message = "An unexpected error occurred." });
            }
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<SurveyResponseDto>> Update(int id, [FromBody] UpdateSurveyDto dto)
        {
            try
            {
                var result = await _surveyService.UpdateAsync(id, dto, GetUserId(), GetUserRole());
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
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error updating survey {SurveyId}", id);
                return StatusCode(500, new { message = "An unexpected error occurred." });
            }
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<SurveyResponseDto>> GetById(int id)
        {
            try
            {
                var result = await _surveyService.GetByIdAsync(id, GetUserId(), GetUserRole());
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
                _logger.LogError(ex, "Unexpected error fetching survey {SurveyId}", id);
                return StatusCode(500, new { message = "An unexpected error occurred." });
            }
        }

        [HttpGet]
        public async Task<ActionResult<PaginatedResult<SurveyListDto>>> GetAll([FromQuery] PaginationParams pagination)
        {
            try
            {
                var result = await _surveyService.GetAllAsync(pagination, GetUserId(), GetUserRole());
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error fetching surveys");
                return StatusCode(500, new { message = "An unexpected error occurred." });
            }
        }

        [HttpPatch("{id}/publish")]
        public async Task<ActionResult<SurveyResponseDto>> Publish(int id)
        {
            try
            {
                var result = await _surveyService.PublishAsync(id, GetUserId(), GetUserRole());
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
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error publishing survey {SurveyId}", id);
                return StatusCode(500, new { message = "An unexpected error occurred." });
            }
        }

        [HttpPatch("{id}/unpublish")]
        public async Task<ActionResult<SurveyResponseDto>> Unpublish(int id)
        {
            try
            {
                var result = await _surveyService.UnpublishAsync(id, GetUserId(), GetUserRole());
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
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error unpublishing survey {SurveyId}", id);
                return StatusCode(500, new { message = "An unexpected error occurred." });
            }
        }

        [HttpPatch("{id}/close")]
        public async Task<ActionResult<SurveyResponseDto>> Close(int id)
        {
            try
            {
                var result = await _surveyService.CloseAsync(id, GetUserId(), GetUserRole());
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
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error closing survey {SurveyId}", id);
                return StatusCode(500, new { message = "An unexpected error occurred." });
            }
        }

        [HttpDelete("{id}")]
        public async Task<ActionResult> Delete(int id)
        {
            try
            {
                await _surveyService.DeleteAsync(id, GetUserId(), GetUserRole());
                return NoContent();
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
                _logger.LogError(ex, "Unexpected error deleting survey {SurveyId}", id);
                return StatusCode(500, new { message = "An unexpected error occurred." });
            }
        }

        [HttpPost("{sourceId}/clone-questions/{targetId}")]
        public async Task<ActionResult> CloneQuestions(int sourceId, int targetId)
        {
            try
            {
                await _surveyService.CloneQuestionsAsync(sourceId, targetId, GetUserId(), GetUserRole());
                return Ok(new { message = "Questions cloned successfully." });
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
                _logger.LogError(ex, "Unexpected error cloning questions from {Source} to {Target}", sourceId, targetId);
                return StatusCode(500, new { message = "An unexpected error occurred." });
            }
        }

        private int GetUserId()
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(value) || !int.TryParse(value, out var id))
                throw new UnauthorizedAccessException("Invalid or missing user identity.");
            return id;
        }

        private string GetUserRole()
        {
            return User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
        }
    }
}
