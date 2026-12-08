using System.Net.Sockets;
using HospitalManagementSystem.Shared;

namespace HospitalManagementSystem.Network;

/// <summary>One connected department terminal on the server side.</summary>
public sealed class ClientConnection : IDisposable
{
    // Only one message can be written at a time. Without this, a reply and a broadcast
    // sent at the same moment could mix their bytes and corrupt the message stream.
    // SemaphoreSlim is used instead of lock because the code inside uses await.
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private readonly TcpClient _tcpClient;
    private int _messagesReceived;
    private int _disposed;

    public ClientConnection(int id, TcpClient tcpClient)
    {
        Id = id;
        _tcpClient = tcpClient;
        Stream = tcpClient.GetStream();
        RemoteEndPoint = tcpClient.Client.RemoteEndPoint?.ToString() ?? "unknown";
        ConnectedAt = DateTime.Now;
        TerminalName = $"Client #{id}";
        Department = "(not registered)";
    }

    public int Id { get; }
    public NetworkStream Stream { get; }
    public string RemoteEndPoint { get; }
    public DateTime ConnectedAt { get; }
    public string TerminalName { get; set; }
    public string Department { get; set; }
    public Task HandlerTask { get; set; }
    public int MessagesReceived => Volatile.Read(ref _messagesReceived);
    public string DisplayName => $"{TerminalName} [{Department}]";

    public void CountReceivedMessage() => Interlocked.Increment(ref _messagesReceived);

    public async Task SendAsync(NetworkMessage message, CancellationToken cancellationToken)
    {
        await _writeLock.WaitAsync(cancellationToken);
        try
        {
            await FramedProtocol.WriteMessageAsync(Stream, message, cancellationToken);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    /// <summary>Closes the socket. A pending ReadAsync then ends with an exception and the handler exits.</summary>
    public void Close() => _tcpClient.Close();

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 1) return;
        _tcpClient.Close();
        _tcpClient.Dispose();
        // _writeLock is not disposed on purpose: a broadcast running on another task may still be
        // inside SendAsync. Disposing it then would throw from Release(). It holds no OS resources.
    }
}
