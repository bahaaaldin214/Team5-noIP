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
                try {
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
        public static extern int Native_RunPipeline_ComputeDEA(
            int sessionId,
            double bodyWeight,
            int gaitProfile,
            double apSpring,
            double mlSpring,
            double maxStep,
            int maxIterations,
            double tol,
            double epsilon);


        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int Native_CreatePatient(string name, string mrn);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int Native_CreateSession(int patientId, string name);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int Native_AddMesh(int sessionId, string name, string path);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void Native_UpdateTransform(int meshId, [In] float[] matrixArray);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int Native_InitializeSession(int sessionId, string workingFolder, string caseName, int laterality, int preOpPostOp);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int Native_RunHipProcessAction(int sessionId, string action);
    }
}
