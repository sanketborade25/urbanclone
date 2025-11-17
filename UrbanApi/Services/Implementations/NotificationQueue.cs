using System.Threading.Channels;
using UrbanApi.Services.Interfaces;

namespace UrbanApi.Services.Implementations
{
    public class NotificationQueue : INotificationQueue, IDisposable
    {
        private readonly Channel<int> _channel;
        private bool _disposed;

        public NotificationQueue(int capacity = 1000)
        {
            // Bounded channel to avoid unbounded memory growth
            var options = new BoundedChannelOptions(capacity)
            {
                SingleReader = true,
                SingleWriter = false,
                FullMode = BoundedChannelFullMode.Wait
            };
            _channel = Channel.CreateBounded<int>(options);
        }

        public async ValueTask EnqueueNotificationAsync(int notificationId, CancellationToken cancellationToken = default)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(NotificationQueue));
            await _channel.Writer.WriteAsync(notificationId, cancellationToken);
        }

        // Expose reader for background service
        public ChannelReader<int> Reader => _channel.Reader;

        public void Dispose()
        {
            if (_disposed) return;
            _channel.Writer.TryComplete();
            _disposed = true;
        }
    }
}
