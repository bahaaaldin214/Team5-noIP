using System;
using System.Text;
using System.Runtime.InteropServices;

namespace DEAPlanningStudio.MAUI.Services
{
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct SessionData
    {
        public int SessionId;
        public string WorkingFolder;
        public string CaseName;
        public int Laterality;
        public int PreOpOrPostOp;

        // DEA Parameters
        public double BodyWeight;
        public double APSpring;
        public double MLSpring;
        public double Tolerance;
        public int Iterations;
        public string GaitParams;
    }

    public static class Native
    {
        private const string DllName = "CpCore";
        private const string BridgeDll = "MatlabBridge";

        static Native()
        {
           
        }

        public static void DebugDependencies()
        {
            if (OperatingSystem.IsWindows())
            {
                try
                {
                    NativeLibrary.Load(DllName);
                    NativeLibrary.Load(BridgeDll);
                }
                catch (DllNotFoundException ex)
                {
                    Console.Error.WriteLine($"Failed to load a dll: {ex.Message}");
                    throw;
                }
            }
        }

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int Native_CreatePatient(string name, string mrn);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int Native_CreateSession(int patientId, string name);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int Native_AddMesh(int sessionId, string name, string path);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void Native_UpdateTransform(int meshId, [In] float[] matrixArray);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int Native_InitializeSession(SessionData data);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int Native_UpdateSession(SessionData data);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int Native_RunHipProcessAction(int sessionId, string action);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int Native_CancelSessionAction(int sessionId);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void Native_SetSessionPropertyString(int sessionId, string name, string value);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void Native_SetSessionPropertyDouble(int sessionId, string name, double value);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "Native_GetSessionPropertyJson")]
        private static extern int Native_GetSessionPropertyJson_Size(int sessionId, string name, IntPtr outBuffer, int bufferSize);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "Native_GetSessionPropertyJson", CharSet = CharSet.Ansi)]
        private static extern int Native_GetSessionPropertyJson_Buffer(int sessionId, string name, StringBuilder outBuffer, int bufferSize);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "Native_GetSessionDEAOutputJson")]
        private static extern int Native_GetSessionDEAOutputJson_Size(int sessionId, IntPtr outBuffer, int bufferSize);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "Native_GetSessionDEAOutputJson", CharSet = CharSet.Ansi)]
        private static extern int Native_GetSessionDEAOutputJson_Buffer(int sessionId, StringBuilder outBuffer, int bufferSize);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "Native_GetLastErrorMessage", CharSet = CharSet.Ansi)]
        private static extern int Native_GetLastErrorMessage_Buffer(StringBuilder outBuffer, int bufferSize);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "Native_GetLastErrorMessage")]
        private static extern int Native_GetLastErrorMessage_Size(IntPtr outBuffer, int bufferSize);

        public static string GetLastErrorMessage()
        {
            int required = Native_GetLastErrorMessage_Size(IntPtr.Zero, 0);
            if (required <= 0) return "Unknown native error";
            var sb = new StringBuilder(required);
            Native_GetLastErrorMessage_Buffer(sb, required);
            return sb.ToString();
        }

        public static string TryGetSessionPropertyJson(int sessionId, string name)
        {
            int required = Native_GetSessionPropertyJson_Size(sessionId, name, IntPtr.Zero, 0);
            if (required <= 0)
            {
                return string.Empty;
            }

            var buffer = new StringBuilder(required);
            int result = Native_GetSessionPropertyJson_Buffer(sessionId, name, buffer, required);
            if (result < 0)
            {
                return string.Empty;
            }

            return buffer.ToString();
        }

        public static string TryGetSessionDEAOutputJson(int sessionId)
        {
            int required = Native_GetSessionDEAOutputJson_Size(sessionId, IntPtr.Zero, 0);
            if (required <= 0)
            {
                return string.Empty;
            }

            var buffer = new StringBuilder(required);
            int result = Native_GetSessionDEAOutputJson_Buffer(sessionId, buffer, required);
            if (result < 0)
            {
                return string.Empty;
            }

            return buffer.ToString();
        }
    }
}

