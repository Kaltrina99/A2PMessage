using MessagingQueueApp.Models;
using Serilog;
using ILogger = Serilog.ILogger;

namespace MessagingQueueApp.Services;

public class MessageProcessor : BackgroundService
{
    private readonly IQueueProvider _queue;
    private readonly MessageRepository _repo;
    private readonly ILogger _logger;
    private readonly int _maxDegreeOfParallelism = 4;
    private readonly int _throttleDelayMs = 250;
    private readonly int _maxRetry = 3;

    public MessageProcessor(IQueueProvider queue, MessageRepository repo, ILogger logger)
    {
        _queue = queue;
        _repo = repo;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var tasks = new List<Task>();
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                while (!stoppingToken.IsCancellationRequested && _queue.TryDequeue(out var msg))
                {
                    tasks.Add(ProcessMessageAsync(msg!, stoppingToken));
                    if (tasks.Count >= _maxDegreeOfParallelism)
                    {
                        var completedTask = await Task.WhenAny(tasks);
                        await completedTask;
                        tasks.Remove(completedTask);
                    }

                    await Task.Delay(_throttleDelayMs, stoppingToken);
                }

                await Task.Delay(500, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        finally
        {
            await Task.WhenAll(tasks);
        }
    }

    private async Task ProcessMessageAsync(Message msg, CancellationToken stoppingToken)
    {
        try
        {
            await _repo.UpdateStatusAsync(msg.Id, MessageStatus.Processing, msg.RetryCount);
            await SimulateExternalApi(stoppingToken);
            await _repo.UpdateStatusAsync(msg.Id, MessageStatus.Processed, msg.RetryCount);
            _logger.Information("Processed message {Id}", msg.Id);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            _queue.Enqueue(msg);
        }
        catch (Exception ex)
        {
            msg.RetryCount++;
            if (msg.RetryCount >= _maxRetry)
            {
                await _repo.UpdateStatusAsync(msg.Id, MessageStatus.DeadLetter, msg.RetryCount);
                _logger.Error(ex, "Message {Id} moved to DeadLetter after {Count} attempts", msg.Id, msg.RetryCount);
            }
            else
            {
                await _repo.UpdateStatusAsync(msg.Id, MessageStatus.Failed, msg.RetryCount);
                _queue.Enqueue(msg);
                _logger.Warning(ex, "Message {Id} failed, retry {Count}", msg.Id, msg.RetryCount);
            }
        }
    }

    private static async Task SimulateExternalApi(CancellationToken stoppingToken)
    {
        var rand = new Random();
        await Task.Delay(rand.Next(200, 1000), stoppingToken);
        if (rand.NextDouble() < 0.2)
            throw new Exception("Simulated external service failure");
    }
}