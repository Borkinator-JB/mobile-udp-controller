using System;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Borkinator.MobileController
{
    public class MobileClient : MonoBehaviour
    {
        public int broadcastPort = 8888;
        public float discoveryTimeout = 5f;
        public float udpSendRate = 0.05f; // 20Hz

        public string ServerIp { get; private set; }
        public int TcpPort { get; private set; }
        public int UdpPort { get; private set; }
        public byte[] SessionGuid { get; private set; }

        private TcpClient tcpClient;
        private UdpClient udpClient;
        private CancellationTokenSource cancelToken;

        public event Action OnConnected;
        public event Action OnDisconnected;
        public event Action<string, string, int, int> OnServerDiscovered; // title, IP

        private bool isRunning = false;

        private void Awake()
        {
            cancelToken = new CancellationTokenSource();
        }

        private void Start()
        {
            isRunning = true;
            _ = RunClientAsync(cancelToken.Token);
        }

        private async Task RunClientAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested && isRunning)
            {
                try
                {
                    await DiscoverServersAsync(token);
                    if (string.IsNullOrEmpty(ServerIp)) continue;

                    await TcpHandshakeAsync(token);
                    OnConnected?.Invoke();

                    var tcpListenTask = ListenForTcpDisconnectAsync(token);
                    var udpLoopTask = SendUdpLoopAsync(token);

                    // Wait until either one finishes (disconnect or UDP failure)
                    await Task.WhenAny(tcpListenTask, udpLoopTask);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("MobileClient error: " + ex.Message);
                }

                OnDisconnected?.Invoke();
                tcpClient?.Close();
                udpClient?.Close();
                tcpClient = null;
                udpClient = null;

                ServerIp = null;
                TcpPort = 0;
                UdpPort = 0;
            }
        }

        #region Discovery

        private async Task DiscoverServersAsync(CancellationToken token)
        {
            var udp = new UdpClient(broadcastPort)
            {
                EnableBroadcast = true
            };
            udp.Client.ReceiveTimeout = (int)(discoveryTimeout * 1000);

            try
            {
                var result = await udp.ReceiveAsync();
                var data = result.Buffer;

                if (data.Length < 11) return;
                if (data[0] != 'B' || data[1] != 'M' || data[2] != 'C' || data[3] != 'T') return;

                int tcpPort = BitConverter.ToUInt16(data, 4);
                int udpPort = BitConverter.ToUInt16(data, 6);
                byte titleLength = data[10];
                string title = System.Text.Encoding.UTF8.GetString(data, 11, titleLength);

                string ip = result.RemoteEndPoint.Address.ToString();
                Debug.Log($"Discovered server: {title} at {ip}");

                OnServerDiscovered?.Invoke(title, ip, tcpPort, udpPort);
            }
            catch { ServerIp = null; }
            finally { udp.Close(); }
        }

        #endregion

        #region TCP

        private async Task TcpHandshakeAsync(CancellationToken token)
        {
            tcpClient = new TcpClient();
            tcpClient.Client.SetSocketOption(
                SocketOptionLevel.Socket,
                SocketOptionName.KeepAlive,
                true);
            await tcpClient.ConnectAsync(ServerIp, TcpPort);

            var stream = tcpClient.GetStream();
            SessionGuid = new byte[16];

            int read = 0;
            while (read < 16)
            {
                read += await stream.ReadAsync(SessionGuid, read, 16 - read, token);
            }

            Debug.Log($"Received session GUID: {BitConverter.ToString(SessionGuid)}");
        }

        private async Task ListenForTcpDisconnectAsync(CancellationToken token)
        {
            var stream = tcpClient.GetStream();
            byte[] buffer = new byte[1];

            try
            {
                while (!token.IsCancellationRequested)
                {
                    int read = await stream.ReadAsync(buffer, 0, 1, token);

                    // If server closed connection, ReadAsync returns 0
                    if (read == 0)
                    {
                        Debug.Log("TCP disconnected by server.");
                        break;
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Normal shutdown
            }
            catch (Exception ex)
            {
                Debug.Log("TCP listen error: " + ex.Message);
            }
        }

        #endregion

        #region UDP

        public float LeftX, LeftY, RightX, RightY;
        public bool ButtonA, ButtonB, ButtonX, ButtonY;

        private async Task SendUdpLoopAsync(CancellationToken token)
        {
            udpClient = new UdpClient();
            while (!token.IsCancellationRequested)
            {
                try
                {
                    var packet = BuildPacket();
                    await udpClient.SendAsync(packet, packet.Length, ServerIp, UdpPort);
                    await Task.Delay(TimeSpan.FromSeconds(udpSendRate), token);
                }
                catch { break; } // reconnect on failure
            }
        }

        private byte[] BuildPacket()
        {
            byte[] packet = new byte[33];
            Array.Copy(SessionGuid, packet, 16);

            byte buttons = 0;
            if (ButtonA) buttons |= 1 << 0;
            if (ButtonB) buttons |= 1 << 1;
            if (ButtonX) buttons |= 1 << 2;
            if (ButtonY) buttons |= 1 << 3;
            packet[16] = buttons;

            Array.Copy(BitConverter.GetBytes(LeftX), 0, packet, 17, 4);
            Array.Copy(BitConverter.GetBytes(LeftY), 0, packet, 21, 4);
            Array.Copy(BitConverter.GetBytes(RightX), 0, packet, 25, 4);
            Array.Copy(BitConverter.GetBytes(RightY), 0, packet, 29, 4);

            return packet;
        }

        #endregion

        public void SetServer(string ip, int tcpPort, int udpPort)
        {
            ServerIp = ip;
            TcpPort = tcpPort;
            UdpPort = udpPort;
        }

        private void OnDestroy()
        {
            cancelToken.Cancel();
            tcpClient?.Close();
            udpClient?.Close();
            isRunning = false;
        }
    }
}