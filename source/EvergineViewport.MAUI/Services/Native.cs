using System;
using System.Runtime.InteropServices;

namespace EvergineViewport.MAUI.Services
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
    }
}
