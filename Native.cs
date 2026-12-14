using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace AimTrace
{
    public enum Game
    {
        KovaaKs,
        Aimlabs
    }

    public static class Games
    {
        public static Game? Identify(string process)
        {
            if (string.IsNullOrWhiteSpace(process)) return null;
            string p = process.Trim().ToLowerInvariant();
            if (p == "fpsaimtrainer" || p == "fpsaimtrainer-win64-shipping" || p.StartsWith("fpsaimtrainer-") || p == "kovaaks" || p.StartsWith("kovaaks-"))
                return Game.KovaaKs;
            if (p == "aimlab" || p == "aimlabs" || p == "aim lab" || p == "aimlab_tb" ||
                p.StartsWith("aimlab_") || p.StartsWith("aimlab-") || p.StartsWith("aimlabs_") || p.StartsWith("aimlabs-") ||
                p == "aimlabclient" || p == "aimlabsclient")
                return Game.Aimlabs;
            return null;
        }

        public static string Label(Game game)
        {
            return game == Game.Aimlabs ? "Aimlabs" : "KovaaK’s";
        }
    }

    public struct Sample
    {
        public long TimeUs;
        public int X;
        public int Y;
        public bool Down;
        public bool Up;

        public bool HasMotion { get { return X != 0 || Y != 0; } }
        public bool HasInput { get { return HasMotion || Down || Up; } }
    }

    public static class Native
    {
        private const int RID_INPUT = 0x10000003;
        private const uint RIM_TYPEMOUSE = 0;
        private const uint RIDEV_REMOVE = 0x00000001;
        private const uint RIDEV_INPUTSINK = 0x00000100;
        private const ushort RI_MOUSE_LEFT_BUTTON_DOWN = 0x0001;
        private const ushort RI_MOUSE_LEFT_BUTTON_UP = 0x0002;
        private const ushort MOUSE_MOVE_ABSOLUTE = 0x0001;
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1 = 19;
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

        public static readonly int SessionId = CurrentSessionId();

        [StructLayout(LayoutKind.Sequential)]
        private struct RawInputDevice
        {
            public ushort Page;
            public ushort Usage;
            public uint Flags;
            public IntPtr Window;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RawInputHeader
        {
            public uint dwType;
            public uint dwSize;
            public IntPtr hDevice;
            public IntPtr wParam;
        }

        private static readonly int HeaderSize = Marshal.SizeOf(typeof(RawInputHeader));

        private static int CurrentSessionId()
        {
            try { return Process.GetCurrentProcess().SessionId; }
            catch { return -1; }
        }

        public static Dictionary<int, Game> RunningGames()
        {
            var found = new Dictionary<int, Game>();
            Process[] list;
            try { list = Process.GetProcesses(); }
            catch { return found; }

            foreach (var proc in list)
            {
                try
                {
                    // Check process name BEFORE SessionId: elevated (Admin) games throw AccessDenied on proc.SessionId
                    // from a non-elevated AimTrace, which previously hid the game completely!
                    Game? g = Games.Identify(proc.ProcessName);
                    if (!g.HasValue) continue;
                    try
                    {
                        if (SessionId >= 0 && proc.SessionId != SessionId) continue;
                    }
                    catch { }
                    found[proc.Id] = g.Value;
                }
                catch { }
                finally
                {
                    try { proc.Dispose(); } catch { }
                }
            }
            return found;
        }

        public static bool ListenForMouse(IntPtr window, bool enabled)
        {
            var devices = new[]
            {
                new RawInputDevice
                {
                    Page = 0x01,
                    Usage = 0x02,
                    Flags = enabled ? RIDEV_INPUTSINK : RIDEV_REMOVE,
                    Window = enabled ? window : IntPtr.Zero
                }
            };
            return RegisterRawInputDevices(devices, 1, (uint)Marshal.SizeOf(typeof(RawInputDevice)));
        }

        public static int ProcessId(IntPtr window)
        {
            if (window == IntPtr.Zero) return 0;
            uint pid;
            GetWindowThreadProcessId(window, out pid);
            return (int)pid;
        }

        public static bool ReadMouse(IntPtr handle, ref byte[] buffer, out int x, out int y, out bool down, out bool up)
        {
            x = 0; y = 0; down = false; up = false;
            uint size = 0;
            if (GetRawInputData(handle, RID_INPUT, null, ref size, (uint)HeaderSize) != 0 || size == 0)
                return false;

            if (buffer == null || buffer.Length < size)
                buffer = new byte[Math.Max((int)size, 64)];

            uint read = GetRawInputData(handle, RID_INPUT, buffer, ref size, (uint)HeaderSize);
            if (read != size || size < HeaderSize + 24)
                return false;

            uint dwType = BitConverter.ToUInt32(buffer, 0);
            if (dwType != RIM_TYPEMOUSE)
                return false;

            int o = HeaderSize;
            ushort usFlags = BitConverter.ToUInt16(buffer, o);
            ushort usButtonFlags = BitConverter.ToUInt16(buffer, o + 4);
            int lLastX = BitConverter.ToInt32(buffer, o + 12);
            int lLastY = BitConverter.ToInt32(buffer, o + 16);

            bool isAbsolute = (usFlags & MOUSE_MOVE_ABSOLUTE) != 0;
            if (!isAbsolute)
            {
                x = lLastX;
                y = lLastY;
            }
            down = (usButtonFlags & RI_MOUSE_LEFT_BUTTON_DOWN) != 0;
            up = (usButtonFlags & RI_MOUSE_LEFT_BUTTON_UP) != 0;
            return x != 0 || y != 0 || down || up;
        }

        public static void EnableDpiAwareness()
        {
            try
            {
                if (!SetProcessDpiAwarenessContext(new IntPtr(-4)))
                    SetProcessDPIAware();
            }
            catch
            {
                try { SetProcessDPIAware(); } catch { }
            }
        }

        public static void EnableDarkTitleBar(IntPtr handle)
        {
            if (handle == IntPtr.Zero) return;
            try
            {
                int useDark = 1;
                if (DwmSetWindowAttribute(handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref useDark, sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(handle, DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1, ref useDark, sizeof(int));
                }
            }
            catch { }
        }

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

        [DllImport("user32.dll")]
        private static extern bool SetProcessDpiAwarenessContext(IntPtr context);

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterRawInputDevices(RawInputDevice[] devices, uint count, uint size);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint GetRawInputData(IntPtr input, uint command, [Out] byte[] data, ref uint size, uint header);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
    }
}
