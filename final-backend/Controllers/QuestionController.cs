using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FeedBackApp.DTOs;
using FeedBackApp.Exceptions;
using FeedBackApp.Interfaces;

namespace FeedBackApp.Controllers
{
    [ApiController]
    [Route("api/surveys/{surveyId}/questions")]
    [Authorize(Roles = "Admin,Creator")]
    public class QuestionController : ControllerBase
    {
        private readonly IQuestionService _questionService;
        private readonly ILogger<QuestionController> _logger;

        public QuestionController(IQuestionService questionService, ILogger<QuestionController> logger)
        {
            _questionService = questionService;
            _logger = logger;
        }

        [HttpPost]
        public async Task<ActionResult<QuestionResponseDto>> AddQuestion(int surveyId, [FromBody] CreateQuestionDto dto)
        {
            try
            {
                var result = await _questionService.AddQuestionAsync(surveyId, dto, GetUserId(), GetUserRole());
                return CreatedAtAction(nameof(GetQuestions), new { surveyId }, result);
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
                _logger.LogError(ex, "Unexpected error adding question to survey {SurveyId}", surveyId);
                return StatusCode(500, new { message = "An unexpected error occurred." });
            }
        }

        [HttpPut("{questionId}")]
        public async Task<ActionResult<QuestionResponseDto>> UpdateQuestion(int surveyId, int questionId, [FromBody] UpdateQuestionDto dto)
        {
            try
            {
                var result = await _questionService.UpdateQuestionAsync(surveyId, questionId, dto, GetUserId(), GetUserRole());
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
                _logger.LogError(ex, "Unexpected error updating question {QuestionId} in survey {SurveyId}", questionId, surveyId);
                return StatusCode(500, new { message = "An unexpected error occurred." });
            }
        }

        [HttpDelete("{questionId}")]
        public async Task<ActionResult> DeleteQuestion(int surveyId, int questionId)
        {
            try
            {
                await _questionService.DeleteQuestionAsync(surveyId, questionId, GetUserId(), GetUserRole());
                return NoContent();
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
                _logger.LogError(ex, "Unexpected error deleting question {QuestionId} from survey {SurveyId}", questionId, surveyId);
                return StatusCode(500, new { message = "An unexpected error occurred." });
            }
        }

        [HttpGet]
        public async Task<ActionResult<List<QuestionResponseDto>>> GetQuestions(int surveyId, [FromQuery] string? type = null)
        {
            try
            {
                var result = await _questionService.GetQuestionsAsync(surveyId, GetUserId(), GetUserRole(), type);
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
                _logger.LogError(ex, "Unexpected error fetching questions for survey {SurveyId}", surveyId);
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
