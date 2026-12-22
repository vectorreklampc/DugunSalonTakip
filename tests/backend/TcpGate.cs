using System.Net;
using System.Net.Sockets;

namespace DugunSalonTakip.Tests;

/// <summary>
/// A TCP door on a fixed loopback port. Closed: connections are refused and open ones are cut.
/// Open: traffic goes to the target port, or, without a target, is accepted and never answered.
/// </summary>
internal sealed class TcpGate : IDisposable
{
    private readonly int? _targetPort;
    private readonly List<TcpClient> _connections = [];
    private TcpListener? _listener;

    private TcpGate(int? targetPort) => _targetPort = targetPort;

    public int Port { get; private set; }

    public static TcpGate Closed()
    {
        var gate = Silent();
        gate.Close();
        return gate;
    }

    public static TcpGate Silent() => Opened(new TcpGate(null));

    public static TcpGate To(int targetPort) => Opened(new TcpGate(targetPort));

    public void Open()
    {
        var listener = new TcpListener(IPAddress.Loopback, Port);
        listener.Start();
        Port = ((IPEndPoint)listener.LocalEndpoint).Port;
        lock (_connections)
        {
            _listener = listener;
        }

        _ = AcceptAsync(listener);
    }

    public void Close()
    {
        lock (_connections)
        {
            _listener?.Dispose();
            _listener = null;
            _connections.ForEach(connection => connection.Dispose());
            _connections.Clear();
        }
    }

    public void Dispose() => Close();

    private static TcpGate Opened(TcpGate gate)
    {
        gate.Open();
        return gate;
    }

    private async Task AcceptAsync(TcpListener listener)
    {
        try
        {
            while (true)
            {
                var client = await listener.AcceptTcpClientAsync();
                if (Keep(client, listener) && _targetPort is { } port)
                {
                    _ = ForwardAsync(client, port, listener);
                }
            }
        }
        catch (Exception error) when (IsCut(error))
        {
            // The gate was closed.
        }
    }

    private async Task ForwardAsync(TcpClient client, int port, TcpListener listener)
    {
        var target = new TcpClient();
        try
        {
            await target.ConnectAsync(IPAddress.Loopback, port);
            if (Keep(target, listener))
            {
                await Task.WhenAny(
                    client.GetStream().CopyToAsync(target.GetStream()),
                    target.GetStream().CopyToAsync(client.GetStream()));
            }
        }
        catch (Exception error) when (IsCut(error))
        {
            // Either side went away.
        }
        finally
        {
            client.Dispose();
            target.Dispose();
        }
    }

    /// <summary>Holds the connection until the gate closes; cuts it at once when the gate has closed already.</summary>
    private bool Keep(TcpClient connection, TcpListener listener)
    {
        lock (_connections)
        {
            if (_listener != listener)
            {
                connection.Dispose();
                return false;
            }

            _connections.Add(connection);
            return true;
        }
    }

    private static bool IsCut(Exception error) =>
        error is SocketException or IOException or ObjectDisposedException or InvalidOperationException;
}
