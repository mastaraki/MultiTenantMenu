using System.Diagnostics;
using MultiTenantMenu.Data.Entities;
using MultiTenantMenu.Services;

namespace MultiTenantMenu.Middleware;

public class TenantMetricsMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<TenantMetricsMiddleware> _logger;

    public TenantMetricsMiddleware(
        RequestDelegate next,
        ILogger<TenantMetricsMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(
        HttpContext context,
        ITenantUsageTracker usageTracker)
    {
        if (context.Items["Tenant"] is not Data.Entities.Tenant tenant)
        {
            await _next(context);
            return;
        }

        long requestBytes = context.Request.ContentLength ?? 0;

        var originalBody = context.Response.Body;
        using var countingBody = new ResponseCountingStream(originalBody);
        var stopwatch = Stopwatch.StartNew();

        context.Response.Body = countingBody;

        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();
            context.Response.Body = originalBody;

            try
            {
                await usageTracker.RecordAsync(
                    tenant.Id,
                    requestBytes + countingBody.BytesWritten,
                    stopwatch.ElapsedMilliseconds);
            }

            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to record usage for tenant {TenantId}",
                    tenant.Id);
            }
        }
    }
}

internal sealed class ResponseCountingStream : Stream
{
    private readonly Stream _inner;
    private long _bytesWritten;

    public ResponseCountingStream(Stream inner) => _inner = inner;

    public long BytesWritten => Interlocked.Read(ref _bytesWritten);

    public override bool CanRead => _inner.CanRead;
    public override bool CanSeek => _inner.CanSeek;
    public override bool CanWrite => _inner.CanWrite;
    public override long Length => _inner.Length;

    public override long Position
    {
        get => _inner.Position;
        set => _inner.Position = value;
    }

    public override void Flush() => _inner.Flush();

    public override Task FlushAsync(CancellationToken cancellationToken) =>
        _inner.FlushAsync(cancellationToken);

    public override int Read(byte[] buffer, int offset, int count) =>
        _inner.Read(buffer, offset, count);

    public override long Seek(long offset, SeekOrigin origin) =>
        _inner.Seek(offset, origin);

    public override void SetLength(long value) =>
        _inner.SetLength(value);

    public override void Write(byte[] buffer, int offset, int count)
    {
        _inner.Write(buffer, offset, count);
        Interlocked.Add(ref _bytesWritten, count);
    }

    public override async Task WriteAsync(
        byte[] buffer, int offset, int count,
        CancellationToken cancellationToken)
    {
        await _inner.WriteAsync(buffer, offset, count, cancellationToken);
        Interlocked.Add(ref _bytesWritten, count);
    }

    public override async ValueTask WriteAsync(
        ReadOnlyMemory<byte> buffer,
        CancellationToken cancellationToken = default)
    {
        await _inner.WriteAsync(buffer, cancellationToken);
        Interlocked.Add(ref _bytesWritten, buffer.Length);
    }

    public override void WriteByte(byte value)
    {
        _inner.WriteByte(value);
        Interlocked.Increment(ref _bytesWritten);
    }
}
