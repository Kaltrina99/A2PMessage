using MessagingQueueApp.Models;
using MessagingQueueApp.Services;
using Microsoft.AspNetCore.Mvc;

namespace MessagingQueueApp.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MessagesController : ControllerBase
{
    private readonly Producer _producer;
    private readonly MessageRepository _repo;

    public MessagesController(Producer producer, MessageRepository repo)
    {
        _producer = producer;
        _repo = repo;
    }

    [HttpPost]
    public async Task<IActionResult> Enqueue([FromBody] Message msg)
    {
        if (string.IsNullOrWhiteSpace(msg.Recipient) || string.IsNullOrWhiteSpace(msg.Content))
            return BadRequest("Recipient and content required.");
        if (!Enum.IsDefined(msg.Type))
            return BadRequest("A valid message type is required.");

        var id = await _producer.ProduceAsync(msg);
        return Accepted(new { id });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var msg = await _repo.GetAsync(id);
        return msg == null ? NotFound() : Ok(msg);
    }

    [HttpGet("all")]
    public async Task<IActionResult> GetAll()
    {
        var all = await _repo.GetAllAsync();
        return Ok(all);
    }

    [HttpGet("stats")]
    public async Task<IActionResult> Stats()
    {
        var statusStats = await _repo.GetStatsByStatusAsync();
        return Ok(statusStats);
    }

    [HttpGet("type-stats")]
    public async Task<IActionResult> TypeStats()
    {
        var typeStats = await _repo.GetStatsByTypeAsync();
        return Ok(typeStats);
    }
    // Get pending messages
    [HttpGet("pending")]
    public async Task<IActionResult> GetPending()
    {
        var pendingMessages = await _repo.GetByStatusAsync(MessageStatus.Pending);
        return Ok(pendingMessages);
    }

    // Update message status manually
    [HttpPost("{id}/status")]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] MessageStatusUpdateRequest request)
    {
        if (!Enum.IsDefined(request.Status) || request.RetryCount < 0)
            return BadRequest("A valid status and non-negative retry count are required.");

        if (!await _repo.UpdateStatusAsync(id, request.Status, request.RetryCount))
            return NotFound();

        return NoContent();
    }

    public class MessageStatusUpdateRequest
    {
        public MessageStatus Status { get; set; }
        public int RetryCount { get; set; } = 0;
    }

}
