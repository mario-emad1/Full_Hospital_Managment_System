using System.Buffers.Binary;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace HospitalManagementSystem.Shared;

/// <summary>
/// Message types used between the Reception Server and the Department Client.
/// This file is shared by both applications (the client project links to it).
/// </summary>
public static class MessageTypes
{
    // Client -> Server
    public const string Hello = "HELLO";                       // Text = department name, Sender = terminal name
    public const string GetDepartments = "GET_DEPARTMENTS";
    public const string GetAppointments = "GET_APPOINTMENTS";   // Text = department name, Argument = date (yyyy-MM-dd)
    public const string FindPatient = "FIND_PATIENT";           // Text = name, phone or patient id
    public const string MessageToReception = "MESSAGE";         // Text = message for the reception desk
    public const string Echo = "ECHO";                          // Text = any text; the server sends it back
    public const string Bye = "BYE";                            // Client is disconnecting

    // Server -> Client
    public const string Welcome = "WELCOME";
    public const string Departments = "DEPARTMENTS";
    public const string Appointments = "APPOINTMENTS";
    public const string Patients = "PATIENTS";
    public const string Ack = "ACK";                            // Confirmation of a received message
    public const string EchoReply = "ECHO_REPLY";
    public const string Notice = "NOTICE";                      // Broadcast or direct notice from reception
    public const string AppointmentUpdate = "APPOINTMENT_UPDATE"; // Argument = department name (or empty for all)
    public const string Error = "ERROR";
    public const string ServerShutdown = "SERVER_SHUTDOWN";
}

/// <summary>One message sent over the TCP connection. It is sent as UTF-8 JSON.</summary>
public sealed class NetworkMessage
{
    public string Type { get; set; }
    public string Sender { get; set; }
    public string Text { get; set; }
    public string Argument { get; set; }
    public List<string> Columns { get; set; }
    public List<string[]> Rows { get; set; }
    public DateTime SentAt { get; set; } = DateTime.Now;

    public static NetworkMessage Create(string type, string text = null, string sender = null, string argument = null)
        => new() { Type = type, Text = text, Sender = sender, Argument = argument };

    public override string ToString() => $"{Type}{(string.IsNullOrEmpty(Text) ? string.Empty : ": " + Text)}";
}

/// <summary>
/// Message framing over a TCP byte stream.
/// TCP has no message boundaries, so every message is sent as:
/// [4-byte length, big-endian][UTF-8 JSON payload of that length].
/// </summary>
public static class FramedProtocol
{
    public const int DefaultPort = 5050;
    public const int MaxMessageBytes = 4 * 1024 * 1024;
    private const int HeaderSize = 4;

    /// <summary>Encodes the message and writes it with one WriteAsync call.</summary>
    public static async Task WriteMessageAsync(NetworkStream stream, NetworkMessage message, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(message);
        var payload = Encoding.UTF8.GetBytes(json);
        if (payload.Length > MaxMessageBytes)
            throw new InvalidDataException("The message is too large to send.");

        var frame = new byte[HeaderSize + payload.Length];
        BinaryPrimitives.WriteInt32BigEndian(frame.AsSpan(0, HeaderSize), payload.Length);
        payload.CopyTo(frame, HeaderSize);

        await stream.WriteAsync(frame, cancellationToken);
        await stream.FlushAsync(cancellationToken);
    }

    /// <summary>
    /// Reads one complete message. Returns null when the remote side closed the connection
    /// normally (0 bytes read before a new message started).
    /// </summary>
    public static async Task<NetworkMessage> ReadMessageAsync(NetworkStream stream, CancellationToken cancellationToken)
    {
        var header = new byte[HeaderSize];
        if (!await ReadExactlyAsync(stream, header, cancellationToken))
            return null;

        var length = BinaryPrimitives.ReadInt32BigEndian(header);
        if (length <= 0 || length > MaxMessageBytes)
            throw new InvalidDataException($"Invalid message length received: {length} bytes.");

        var payload = new byte[length];
        if (!await ReadExactlyAsync(stream, payload, cancellationToken))
            throw new IOException("The connection was closed in the middle of a message.");

        var json = Encoding.UTF8.GetString(payload);
        try
        {
            return JsonSerializer.Deserialize<NetworkMessage>(json)
                   ?? throw new InvalidDataException("An empty message was received.");
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("A message with an invalid format was received.", ex);
        }
    }

    /// <summary>Keeps calling ReadAsync until the buffer is full. ReadAsync may return fewer bytes than asked.</summary>
    private static async Task<bool> ReadExactlyAsync(NetworkStream stream, byte[] buffer, CancellationToken cancellationToken)
    {
        var offset = 0;
        while (offset < buffer.Length)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(offset, buffer.Length - offset), cancellationToken);
            if (read == 0)
            {
                if (offset == 0) return false; // clean close between messages
                throw new IOException("The connection was closed in the middle of a message.");
            }
            offset += read;
        }
        return true;
    }
}
