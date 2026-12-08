using MessagingQueueApp.Controllers;
using MessagingQueueApp.Models;
using MessagingQueueApp.Services;
using Microsoft.AspNetCore.Mvc;
using Serilog;

namespace MessagingQueueApp.Tests;

public class MessagesControllerUnitTests
{
    [Fact]
    public async Task Enqueue_InvalidMessageType_ReturnsBadRequest()
    {
        var controller = CreateController(new StubMessageRepository());
        var message = new Message
        {
            Type = (MessageType)999,
            Recipient = "recipient",
            Content = "message"
        };

        var result = await controller.Enqueue(message);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Theory]
    [InlineData((MessageStatus)999, 0)]
    [InlineData(MessageStatus.Processed, -1)]
    public async Task UpdateStatus_InvalidInput_ReturnsBadRequest(MessageStatus status, int retryCount)
    {
        var controller = CreateController(new StubMessageRepository());

        var result = await controller.UpdateStatus(
            Guid.NewGuid(),
            new MessagesController.MessageStatusUpdateRequest
            {
                Status = status,
                RetryCount = retryCount
            });

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task UpdateStatus_UnknownMessage_ReturnsNotFound()
    {
        var controller = CreateController(new StubMessageRepository { UpdateSucceeded = false });

        var result = await controller.UpdateStatus(
            Guid.NewGuid(),
            new MessagesController.MessageStatusUpdateRequest { Status = MessageStatus.Processed });

        Assert.IsType<NotFoundResult>(result);
    }

    private static MessagesController CreateController(StubMessageRepository repository)
    {
        var logger = new LoggerConfiguration().CreateLogger();
        var producer = new Producer(new InMemoryQueue(), repository, logger);
        return new MessagesController(producer, repository);
    }

    private sealed class StubMessageRepository : MessageRepository
    {
        public StubMessageRepository() : base("Host=localhost;Database=unused")
        {
        }

        public bool UpdateSucceeded { get; init; } = true;

        public override Task<bool> UpdateStatusAsync(Guid id, MessageStatus status, int retryCount = 0) =>
            Task.FromResult(UpdateSucceeded);
    }
}
