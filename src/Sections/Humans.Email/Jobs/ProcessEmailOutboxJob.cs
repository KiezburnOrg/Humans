using Humans.Base.Attributes;
using Humans.Base.Interfaces;
using Humans.Email.Services;

namespace Humans.Email.Jobs;

[StaysOnWhenSectionIsOff]
internal sealed class ProcessEmailOutboxJob(IEmailOutboxProcessor outbox) : IRecurringJob
{
    public Task ExecuteAsync(CancellationToken cancellationToken = default)
        => outbox.ProcessQueuedAsync(cancellationToken);
}
