#if (UNITY_STANDALONE || UNITY_EDITOR) && !UNITY_WEBGL
#define HAS_SERIAL
#endif

using UnityEngine;
using System;
using System.Threading;
#if HAS_SERIAL
using System.IO.Ports;
#endif

public class SerialSoundListener : MonoBehaviour
{
    [Header("Serial Port")]
    [Tooltip("Windows: COM3/COM4; macOS: /dev/tty.usbmodemXXXX 或 /dev/tty.usbserial-XXXX")]
    public string portName = "";
    public int baudRate = 115200;

    [Header("Diagnostics")]
    public bool autoPickFirstPort = true;
    public bool logLines = true;

    [Header("Debug/Fallback")]
    public bool allowKeyboardSimulate = false;
    public KeyCode simulateKey = KeyCode.Space;

    volatile bool _soundEvent = false;

#if HAS_SERIAL
    SerialPort _port;
    Thread _readThread;
    volatile bool _running = false;
#endif

    void Start()
    {
#if HAS_SERIAL
        try
        {
            if (string.IsNullOrEmpty(portName) && autoPickFirstPort)
            {
                foreach (var p in SerialPort.GetPortNames())
                {
                    if (p.ToLower().Contains("usb") || p.ToUpper().StartsWith("COM"))
                    { portName = p; break; }
                }
            }

            _port = new SerialPort(portName, baudRate);
            _port.NewLine = "\n";
            _port.ReadTimeout = 50;
            _port.Open();

            _running = true;
            _readThread = new Thread(ReadLoop) { IsBackground = true };
            _readThread.Start();

            Debug.Log($"[Serial] Opened {portName}");
        }
        catch (Exception e)
        {
            Debug.LogError($"[Serial] Open failed: {e.Message}");
        }
#else
        Debug.LogWarning("[Serial] System.IO.Ports 不可用；可临时用键盘模拟或切到 .NET Framework 4.x");
#endif
    }

#if HAS_SERIAL
    void ReadLoop()
    {
        while (_running && _port != null && _port.IsOpen)
        {
            try
            {
                string line = _port.ReadLine();
                if (logLines) Debug.Log("[SerialRaw] " + line);
                line = line.Trim();

                if (string.Equals(line, "SOUND", StringComparison.OrdinalIgnoreCase))
                {
                    _soundEvent = true;
                    if (logLines) Debug.Log("[Serial] SOUND event flagged");
                }
            }
            catch (TimeoutException) { }
            catch (Exception e)
            {
                if (logLines) Debug.LogWarning("[Serial] " + e.Message);
            }
        }
    }
#endif

    void Update()
    {
        if (allowKeyboardSimulate && Input.GetKeyDown(simulateKey))
            _soundEvent = true;
    }

    public bool ConsumeSoundEvent()
    {
        if (_soundEvent)
        {
            _soundEvent = false;
            return true;
        }
        return false;
    }

    void OnDestroy()
    {
#if HAS_SERIAL
        try { _running = false; _readThread?.Join(200); } catch { }
        try { if (_port != null && _port.IsOpen) _port.Close(); } catch { }
#endif
    }
}
