using System;
using System.Runtime.InteropServices;

namespace EvergineViewport.MAUI.Services
{

    internal static class NativeTest
    {
        [DllImport("Test", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]    // native bool (1 byte) → C# bool
        public static extern bool pao_init();
    }

    public static class Native
    {
        private const string DllName = "CpCore";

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