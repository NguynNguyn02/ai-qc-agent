using MassTransit;
using Microsoft.Extensions.Logging;

namespace AiQc.Infrastructure.MassTransit.Consumers;

public class FaultConsumer<T> : IConsumer<Fault<T>>
{
    private ILogger _logger;

    public FaultConsumer(ILogger<T> logger)
    {

        _logger = logger;
    }

    public async Task Consume(ConsumeContext<Fault<T>> context)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine();
        Console.WriteLine("There was an error {0}:", context.Message.Message);
        Console.ResetColor();
        await Task.CompletedTask;
    }
}
