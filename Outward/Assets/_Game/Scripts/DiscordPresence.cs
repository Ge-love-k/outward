using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Threading;
using UnityEngine;

public class DiscordPresence : MonoBehaviour
{
    private const string ClientId = "1587833112514269437";

    private static DiscordPresence instance;
    private readonly ManualResetEventSlim stopEvent = new ManualResetEventSlim(false);
    private Thread workerThread;
    private long startTimestamp;
    private int processId;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        GameObject host = new GameObject("DiscordPresence");
        DontDestroyOnLoad(host);
        host.AddComponent<DiscordPresence>();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        startTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        processId = Process.GetCurrentProcess().Id;
        workerThread = new Thread(RunPipeLoop)
        {
            IsBackground = true,
            Name = "DiscordPresence"
        };
        workerThread.Start();
#endif
    }

    private void OnApplicationQuit()
    {
        stopEvent.Set();
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            stopEvent.Set();
            instance = null;
        }
    }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    private void RunPipeLoop()
    {
        NamedPipeClientStream pipe = ConnectPipe();
        if (pipe == null) return;

        using (pipe)
        {
            try
            {
                string handshake = "{\"v\":1,\"client_id\":\"" + ClientId + "\"}";
                WriteFrame(pipe, 0, handshake);
                if (!ReadFrame(pipe)) return;

                string setActivity =
                    "{\"cmd\":\"SET_ACTIVITY\",\"args\":{\"pid\":" +
                    processId +
                    ",\"activity\":{\"type\":0,\"timestamps\":{\"start\":" +
                    startTimestamp +
                    "}}},\"nonce\":\"" +
                    Guid.NewGuid().ToString("N") +
                    "\"}";

                WriteFrame(pipe, 1, setActivity);
                ReadFrame(pipe);

                stopEvent.Wait();

                if (pipe.IsConnected)
                {
                    string clearActivity =
                        "{\"cmd\":\"SET_ACTIVITY\",\"args\":{\"pid\":" +
                        processId +
                        ",\"activity\":null},\"nonce\":\"" +
                        Guid.NewGuid().ToString("N") +
                        "\"}";
                    WriteFrame(pipe, 1, clearActivity);
                }
            }
            catch
            {
            }
        }
    }

    private static NamedPipeClientStream ConnectPipe()
    {
        for (int i = 0; i < 10; i++)
        {
            NamedPipeClientStream candidate = null;
            try
            {
                candidate = new NamedPipeClientStream(".", "discord-ipc-" + i, PipeDirection.InOut);
                candidate.Connect(150);
                if (candidate.IsConnected)
                {
                    return candidate;
                }
                candidate.Dispose();
            }
            catch
            {
                if (candidate != null) candidate.Dispose();
            }
        }
        return null;
    }

    private static void WriteFrame(Stream stream, int opcode, string json)
    {
        byte[] payload = Encoding.UTF8.GetBytes(json);
        byte[] header = new byte[8];
        Array.Copy(BitConverter.GetBytes(opcode), 0, header, 0, 4);
        Array.Copy(BitConverter.GetBytes(payload.Length), 0, header, 4, 4);
        stream.Write(header, 0, 8);
        stream.Write(payload, 0, payload.Length);
        stream.Flush();
    }

    private static bool ReadFrame(Stream stream)
    {
        byte[] header = new byte[8];
        if (!ReadExact(stream, header, 8)) return false;
        int length = BitConverter.ToInt32(header, 4);
        if (length < 0 || length > 1048576) return false;
        if (length == 0) return true;
        byte[] body = new byte[length];
        return ReadExact(stream, body, length);
    }

    private static bool ReadExact(Stream stream, byte[] buffer, int count)
    {
        int offset = 0;
        while (offset < count)
        {
            int read = stream.Read(buffer, offset, count - offset);
            if (read <= 0) return false;
            offset += read;
        }
        return true;
    }
#endif
}
