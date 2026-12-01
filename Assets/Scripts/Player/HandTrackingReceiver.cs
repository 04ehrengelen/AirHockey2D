using UnityEngine;
using System;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

[RequireComponent(typeof(Rigidbody2D))]
public class HandTrackingReceiver : MonoBehaviour
{
    [Header("UDP Settings")]
    public int port = 5052;

    [Header("Paddle Boundaries")]
    public float minX = -4f;
    public float maxX = -0.35f;
    public float minY = -2f;
    public float maxY = 2f;

    [Header("Movement Settings")]
    public float smoothSpeed = 15f;

    private Rigidbody2D rb;
    private UdpClient udpClient;
    private Thread receiveThread;

    private volatile bool isRunning;

    private readonly object dataLock = new object();

    private Vector2 receivedPosition;
    private bool hasReceivedPosition;

    private Vector2 targetPosition;

    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        targetPosition = rb.position;

        // Mengambil Sensitivity dari Settings sebagai kecepatan maksimal paddle
        RefreshSensitivity();

        Debug.Log("Sensitivity Webcam: " + smoothSpeed);

        StartUDP();
    }

    public void RefreshSensitivity()
    {
        smoothSpeed = GameSettings.sensitivity;
    }

    private void StartUDP()
    {
        try
        {
            udpClient = new UdpClient(port);

            isRunning = true;

            receiveThread = new Thread(ReceiveData);
            receiveThread.IsBackground = true;
            receiveThread.Start();

            Debug.Log("UDP Receiver aktif pada port " + port);
        }
        catch (Exception e)
        {
            Debug.LogError("Gagal menjalankan UDP: " + e.Message);
        }
    }

    private void ReceiveData()
    {
        IPEndPoint remoteEndPoint =
            new IPEndPoint(IPAddress.Any, 0);

        while (isRunning)
        {
            try
            {
                byte[] data = udpClient.Receive(ref remoteEndPoint);

                string message = Encoding.UTF8.GetString(data);

                string[] coordinates = message.Split(',');

                if (coordinates.Length != 2)
                    continue;

                float x = float.Parse(
                    coordinates[0],
                    CultureInfo.InvariantCulture
                );

                float y = float.Parse(
                    coordinates[1],
                    CultureInfo.InvariantCulture
                );

                x = Math.Max(0f, Math.Min(1f, x));
                y = Math.Max(0f, Math.Min(1f, y));

                lock (dataLock)
                {
                    receivedPosition = new Vector2(x, y);
                    hasReceivedPosition = true;
                }
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch (SocketException)
            {
                if (!isRunning)
                    break;
            }
            catch (Exception e)
            {
                Debug.LogWarning(
                    "Kesalahan menerima UDP: " + e.Message
                );
            }
        }
    }

    private void Update()
    {
        lock (dataLock)
        {
            if (hasReceivedPosition)
            {
                targetPosition = new Vector2(
                    Mathf.Lerp(minX, maxX, receivedPosition.x),
                    Mathf.Lerp(maxY, minY, receivedPosition.y)
                );
            }
        }
    }

    private void FixedUpdate()
    {
        if (rb == null)
            return;

        float maxPaddleSpeed = Mathf.Max(8f, smoothSpeed);

        Vector2 nextPosition = Vector2.MoveTowards(
            rb.position,
            targetPosition,
            maxPaddleSpeed * Time.fixedDeltaTime
        );

        nextPosition.x = Mathf.Clamp(
            nextPosition.x,
            minX,
            maxX
        );

        nextPosition.y = Mathf.Clamp(
            nextPosition.y,
            minY,
            maxY
        );

        rb.MovePosition(nextPosition);
    }

    private void OnDestroy()
    {
        isRunning = false;

        if (udpClient != null)
        {
            udpClient.Close();
            udpClient = null;
        }

        if (receiveThread != null &&
            receiveThread.IsAlive)
        {
            receiveThread.Join(500);
        }
    }
}