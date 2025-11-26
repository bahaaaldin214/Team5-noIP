using System;
using System.Runtime.InteropServices;

namespace EvergineViewport.MAUI.Services
{
    public static class Native
    {
        // Ensure this matches your compiled DLL name (CpCore.dll)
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