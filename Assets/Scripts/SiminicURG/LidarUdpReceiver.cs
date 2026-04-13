using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Collections.Concurrent;
using UnityEngine;

public class LidarUdpReceiver : MonoBehaviour
{
    [Header("UDP Settings")]
    public int listenPort = 33333;

    [Header("Unit Scale (cm -> m = 0.01)")]
    public double unitScale = 0.01;   // 1 cm = 0.01 m

    private UdpClient udpClient;
    private Thread receiveThread;
    private volatile bool running;

    // Thread-safe queue gửi dữ liệu sang main thread
    public static ConcurrentQueue<LidarPoint> pointQueue = new ConcurrentQueue<LidarPoint>();

    void Start()
    {
        try
        {
            udpClient = new UdpClient(listenPort);
            running = true;

            receiveThread = new Thread(ReceiveLoop);
            receiveThread.IsBackground = true;
            receiveThread.Start();

            Debug.Log("✅ UDP Receiver started on port " + listenPort);
        }
        catch (Exception e)
        {
            Debug.LogError("❌ UDP Start Error: " + e);
        }
    }

    void ReceiveLoop()
    {
        IPEndPoint remoteEP = new IPEndPoint(IPAddress.Any, 0);

        while (running)
        {
            try
            {
                byte[] data = udpClient.Receive(ref remoteEP);

                if (data.Length != 17)
                {
                    continue;
                }

                ParsePacket(data);
            }
            catch (SocketException ex)
            {
                // Khi Stop Play → socket bị đóng → bỏ qua
                if (!running)
                    break;

                Debug.LogError("Socket error: " + ex.Message);
            }
            catch (ObjectDisposedException)
            {
                // Socket đã bị dispose khi shutdown
                break;
            }
            catch (Exception e)
            {
                Debug.LogError("Receive error: " + e.Message);
            }
        }
    }

    void ParsePacket(byte[] data)
    {
        // C++ struct:
        // uint8_t lidar_id (1 byte)
        // double x (8 bytes)
        // double y (8 bytes)
        // Total = 17 bytes

        byte lidarId = data[0];

        double x = BitConverter.ToDouble(data, 1);
        double y = BitConverter.ToDouble(data, 9);

        // Convert cm → m
        x *= unitScale;
        y *= unitScale;

        pointQueue.Enqueue(new LidarPoint(lidarId, x, y));
    }

    void OnDestroy()
    {
        running = false;

        try
        {
            if (udpClient != null)
            {
                udpClient.Close();
                udpClient = null;
            }
        }
        catch { }

        try
        {
            if (receiveThread != null && receiveThread.IsAlive)
                receiveThread.Join();
        }
        catch { }
    }
}

public struct LidarPoint
{
    public byte lidarId;
    public double x;
    public double y;

    public LidarPoint(byte id, double px, double py)
    {
        lidarId = id;
        x = px;
        y = py;
    }
}