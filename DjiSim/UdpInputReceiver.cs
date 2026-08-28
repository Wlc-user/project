using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using Aero.Sim;

namespace Aero.DjiSim
{
    /// <summary>
    /// Receives ControlInput via UDP (from AeroLine)
    /// </summary>
    public class UdpInputReceiver
    {
        private readonly int port;
        private UdpClient? udpClient;
        private Thread? receiveThread;
        private volatile bool running;
        
        // Latest received input
        public ControlInput LatestInput { get; private set; }
        public bool HasNewInput { get; private set; }
        
        public UdpInputReceiver(int port)
        {
            this.port = port;
            LatestInput = new ControlInput
            {
                Throttle = 0.5f,  // Default hover
                Pitch = 0f,
                Roll = 0f,
                Yaw = 0f
            };
        }
        
        public void Start()
        {
            running = true;
            udpClient = new UdpClient(port);
            receiveThread = new Thread(ReceiveLoop);
            receiveThread.IsBackground = true;
            receiveThread.Start();
        }
        
        private void ReceiveLoop()
        {
            IPEndPoint remoteEndPoint = new IPEndPoint(IPAddress.Any, 0);
            
            while (running)
            {
                try
                {
                    byte[] data = udpClient!.Receive(ref remoteEndPoint);
                    
                    // Parse ControlInput (32 bytes)
                    if (data.Length >= 32)
                    {
                        ControlInput input = new ControlInput();
                        input.Sequence = BitConverter.ToUInt32(data, 0);
                        input.Pitch = BitConverter.ToSingle(data, 4);
                        input.Roll = BitConverter.ToSingle(data, 8);
                        input.Yaw = BitConverter.ToSingle(data, 12);
                        input.Throttle = BitConverter.ToSingle(data, 16);
                        input.Brake = BitConverter.ToUInt32(data, 20);
                        input.Reset = BitConverter.ToUInt32(data, 24);
                        input.Reserved = BitConverter.ToUInt32(data, 28);
                        
                        LatestInput = input;
                        HasNewInput = true;
                    }
                }
                catch (SocketException)
                {
                    // Socket closed
                    break;
                }
                catch (Exception)
                {
                    // Ignore malformed packets
                }
            }
        }
        
        public ControlInput GetLatestInput()
        {
            HasNewInput = false;
            return LatestInput;
        }
        
        public void Stop()
        {
            running = false;
            udpClient?.Close();
            receiveThread?.Join(500);
        }
    }
}
