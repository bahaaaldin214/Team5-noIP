using System;
using System.Runtime.InteropServices;

namespace EvergineViewport.MAUI.Services
{

    public static class Native
    {
        private const string DllName = "CpCore";
        private const string BridgeDll = "MatlabBridge";

        static Native()
        {
            if (OperatingSystem.IsWindows())
            {

                NativeLibrary.Load(BridgeDll);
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
        public static extern void Native_RunPipeline_MakePatches(int meshId);
    }
}