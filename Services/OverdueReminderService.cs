using Microsoft.EntityFrameworkCore;
using VehoraBackend.Data;

namespace VehoraBackend.Services;

/// <summary>
/// Background service that runs every 24 hours and sends
/// email reminders to customers with unpaid invoices older than 1 month.
/// </summary>
public class OverdueReminderService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OverdueReminderService> _logger;

    // Run every 24 hours
    private readonly TimeSpan _interval = TimeSpan.FromHours(24);

    public OverdueReminderService(
        IServiceScopeFactory scopeFactory,
        ILogger<OverdueReminderService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Overdue Reminder Service started.");

        // Wait 30 seconds after startup before first run
        await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            await SendOverdueRemindersAsync();
            await Task.Delay(_interval, stoppingToken);
        }
    }

    private async Task SendOverdueRemindersAsync()
    {
        _logger.LogInformation("Checking for overdue invoices at {Time}", DateTime.UtcNow);

        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var emailService = scope.ServiceProvider.GetRequiredService<EmailService>();

        // Use UTC and subtract 1 month — invoice must be strictly older than 1 month
        var cutoffDate = DateTime.UtcNow.AddMonths(-1);

        // Find all unpaid invoices strictly older than 1 month
        var overdueInvoices = await db.SalesInvoices
            .Include(s => s.Customer)
            .Where(s => !s.IsPaid && s.InvoiceDate.ToUniversalTime() < cutoffDate)
            .ToListAsync();

        if (!overdueInvoices.Any())
        {
            _logger.LogInformation("No overdue invoices found. No reminders sent.");
            return;
        }

        // Group by customer
        var grouped = overdueInvoices
            .GroupBy(s => s.Customer)
            .ToList();

        _logger.LogInformation(
            "Found {CustomerCount} customer(s) with overdue invoices. Sending reminders...",
            grouped.Count);

        foreach (var group in grouped)
        {
            var customer = group.Key;

            // Skip if customer has no email
            if (customer == null || string.IsNullOrWhiteSpace(customer.Email))
            {
                _logger.LogWarning("Skipping customer with no email.");
                continue;
            }

            try
            {
                await emailService.SendOverdueReminderAsync(customer, group.ToList());
                _logger.LogInformation(
                    "Reminder sent to {CustomerName} ({Email}) for {Count} overdue invoice(s).",
                    customer.FullName, customer.Email, group.Count());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send reminder to {Email}.", customer.Email);
            }
        }

        _logger.LogInformation("Overdue reminder job completed at {Time}.", DateTime.UtcNow);
    }
}
