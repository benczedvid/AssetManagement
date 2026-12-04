using AssetManagement.Application.Inventories.Notifications;
using Quartz;

namespace AssetManagement.WebApi.BackgroundJobs
{
    /// <summary>
    /// Sends the reminder e-mail of the inventories in progress whose due date is near.
    /// </summary>
    [DisallowConcurrentExecution]
    public sealed class InventoryReminderJob : IJob
    {
        private readonly IInventoryNotificationService _notificationService;
        private readonly ILogger<InventoryReminderJob> _logger;

        public InventoryReminderJob(IInventoryNotificationService notificationService, ILogger<InventoryReminderJob> logger)
        {
            ArgumentNullException.ThrowIfNull(notificationService);
            ArgumentNullException.ThrowIfNull(logger);

            _notificationService = notificationService;
            _logger = logger;
        }

        public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(context);

            try
            {
                var sent = await _notificationService.SendDueRemindersAsync(cancellationToken);

                _logger.LogInformation(
                    "The inventory reminder job completed. RemindersSent: {RemindersSent}, FireInstanceId: {FireInstanceId}",
                    sent,
                    context.FireInstanceId);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning("The inventory reminder job was cancelled. FireInstanceId: {FireInstanceId}", context.FireInstanceId);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "The inventory reminder job failed. FireInstanceId: {FireInstanceId}", context.FireInstanceId);

                throw new JobExecutionException(exception)
                {
                    RefireImmediately = false
                };
            }
        }
    }
}
