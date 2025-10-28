using System;
using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace HipProcessMaui.Services
{
    /// <summary>
    /// Cross-platform loader names for the native C++ core.
    /// Rename if your C++ artifact uses a different basename.
    /// </summary>
    internal static class NativeLibName
    {
#if WINDOWS
        public const string Name = "pao_core"; // pao_core.dll
#elif MACCATALYST || MACOS
        public const string Name = "pao_core"; // libpao_core.dylib
#else // Linux/Android/iOS (device)
        public const string Name = "pao_core"; // libpao_core.so
#endif
    }

    // ---------- Native Interop Types ----------

    // UTF-8 marshaling for .NET 7+
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void ProgressCallback(double fraction, IntPtr messageUtf8 /* const char* or null */);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void LogCallback(int level, IntPtr messageUtf8 /* const char* */);

    /// <summary>
    /// SafeHandle for any opaque native handle (mesh, session, results, etc.)
    /// </summary>
    public sealed class NativeHandle : SafeHandle
    {
        private NativeHandle() : base(IntPtr.Zero, ownsHandle: true) { }
        public NativeHandle(IntPtr ptr, bool owns = true) : base(IntPtr.Zero, owns)
        {
            SetHandle(ptr);
        }
        public override bool IsInvalid => handle == IntPtr.Zero;

        protected override bool ReleaseHandle()
        {
            if (IsInvalid) return true;
            try { Native.free_handle(handle); }
            catch { /* swallow */ }
            return true;
        }
    }

    // Core parameter PODs (mirror C++ headers exactly)
    [StructLayout(LayoutKind.Sequential)]
    public struct PaoParams
    {
        public double CutThicknessMm;
        public double ToolRadiusMm;
        public int EnableSmoothing;
        public double SmoothLambda;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct DeaParams
    {
        public int MaxIters;
        public double Tolerance;
        public double StepSize;
        public int Threads; // 0 = auto
        public int EnableCollisionChecks; // 0/1
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct AlignParams
    {
        public int Method; // 0=ICP,1=Landmarks, etc.
        public double MaxDistance;
        public int MaxIters;
    }

    // ---------- Native Signatures ----------
    internal static class Native
    {
        // ---------- Lifecycle ----------
        [DllImport(NativeLibName.Name, EntryPoint = "pao_init",
            CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool init();

        [DllImport(NativeLibName.Name, EntryPoint = "pao_shutdown",
            CallingConvention = CallingConvention.Cdecl)]
        internal static extern void shutdown();

        [DllImport(NativeLibName.Name, EntryPoint = "pao_get_last_error",
            CallingConvention = CallingConvention.Cdecl)]
        internal static extern IntPtr get_last_error(); // UTF-8 const char*

        [DllImport(NativeLibName.Name, EntryPoint = "pao_set_logger",
            CallingConvention = CallingConvention.Cdecl)]
        internal static extern void set_logger(LogCallback? logger);

        [DllImport(NativeLibName.Name, EntryPoint = "pao_set_progress_callback",
            CallingConvention = CallingConvention.Cdecl)]
        internal static extern void set_progress(ProgressCallback? cb);


        // ---------- Mesh I/O ----------
        [DllImport(NativeLibName.Name, EntryPoint = "pao_load_mesh",
            CallingConvention = CallingConvention.Cdecl,
            CharSet = CharSet.Ansi)]
        internal static extern NativeHandle load_mesh(
            [MarshalAs(UnmanagedType.LPUTF8Str)] string pathUtf8);

        [DllImport(NativeLibName.Name, EntryPoint = "pao_create_mesh_from_arrays",
            CallingConvention = CallingConvention.Cdecl)]
        internal static extern unsafe NativeHandle create_mesh_from_arrays(
            double* verticesXYZ, int vertexCount,
            int* triIndices, int triCount);

        [DllImport(NativeLibName.Name, EntryPoint = "pao_save_mesh",
            CallingConvention = CallingConvention.Cdecl,
            CharSet = CharSet.Ansi)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool save_mesh(NativeHandle mesh,
            [MarshalAs(UnmanagedType.LPUTF8Str)] string pathUtf8);

        [DllImport(NativeLibName.Name, EntryPoint = "pao_free_handle",
            CallingConvention = CallingConvention.Cdecl)]
        internal static extern void free_handle(IntPtr handle);

        // ---------- Pipeline ----------
        [DllImport(NativeLibName.Name, EntryPoint = "pao_preprocess",
            CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool preprocess(NativeHandle mesh);

        [DllImport(NativeLibName.Name, EntryPoint = "pao_align",
            CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool align(NativeHandle src, NativeHandle dst, in AlignParams p);

        [DllImport(NativeLibName.Name, EntryPoint = "pao_pao_cut",
            CallingConvention = CallingConvention.Cdecl)]
        internal static extern NativeHandle pao_cut(NativeHandle input, in PaoParams p);

        [DllImport(NativeLibName.Name, EntryPoint = "pao_dea_solve",
            CallingConvention = CallingConvention.Cdecl)]
        internal static extern NativeHandle dea_solve(NativeHandle mesh, in DeaParams p, IntPtr cancelFlag /* int* or null */);

        // ---------- Results ----------
        [DllImport(NativeLibName.Name, EntryPoint = "pao_get_scalar_field_info",
            CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool get_scalar_field_info(NativeHandle result, out int count);

        [DllImport(NativeLibName.Name, EntryPoint = "pao_copy_scalar_field",
            CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern unsafe bool copy_scalar_field(NativeHandle result, double* outBuffer, int count);

        // ---------- Rendering (optional) ----------
        [DllImport(NativeLibName.Name, EntryPoint = "pao_attach_render_target",
            CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool attach_render_target(IntPtr nativeSurface);

        [DllImport(NativeLibName.Name, EntryPoint = "pao_render_frame",
            CallingConvention = CallingConvention.Cdecl)]
        internal static extern void render_frame();
    }

    // ---------- High-level service ----------

    public interface INativeBridgeService : IDisposable
    {
        void SetLogger(Action<int, string>? sink);
        void SetProgress(IProgress<(double fraction, string? message)>? progress);

        NativeHandle LoadMesh(string path);
        Task<NativeHandle> LoadMeshAsync(string path, CancellationToken ct = default);

        unsafe NativeHandle CreateMeshFromArrays(ReadOnlySpan<double> verticesXYZ, ReadOnlySpan<int> triIndices);

        void Preprocess(NativeHandle mesh);
        void Align(NativeHandle src, NativeHandle dst, AlignParams p);
        NativeHandle PaoCut(NativeHandle mesh, PaoParams p);
        Task<NativeHandle> DeaSolveAsync(NativeHandle mesh, DeaParams p, CancellationToken ct = default);

        double[] GetScalarField(NativeHandle result);

        // Optional rendering hookup
        bool AttachRenderTarget(IntPtr nativeSurface);
        void RenderFrame();
    }

    public sealed class NativeBridgeService : INativeBridgeService
    {
        private volatile int _cancelFlag; // 0/1 shared with native
        private GCHandle? _cancelHandle;  // pinned when needed
        private ProgressCallback? _progressCb;
        private LogCallback? _logCb;
        private IProgress<(double, string?)>? _progress;

        public NativeBridgeService()
        {
            if (!Native.init())
                ThrowLastError("pao_init failed");
            AppDomain.CurrentDomain.ProcessExit += (_, __) => Dispose();
        }

        public void Dispose()
        {
            try
            {
                _cancelHandle?.Free();
                _cancelHandle = null;
            }
            catch { /* ignored */ }
            Native.shutdown();
        }

        public void SetLogger(Action<int, string>? sink)
        {
            _logCb = sink is null ? null : new LogCallback((level, msgPtr) =>
            {
                var msg = Utf8ToString(msgPtr);
                sink(level, msg);
            });
            Native.set_logger(_logCb!);
        }

        public void SetProgress(IProgress<(double fraction, string? message)>? progress)
        {
            _progress = progress;
            _progressCb = progress is null ? null : new ProgressCallback((f, msgPtr) =>
            {
                _progress!.Report((f, Utf8ToStringAllowNull(msgPtr)));
            });
            Native.set_progress(_progressCb!);
        }

        public NativeHandle LoadMesh(string path)
        {
            EnsureFile(path);
            var h = Native.load_mesh(path);
            if (h is null || h.IsInvalid) ThrowLastError($"pao_load_mesh failed: {path}");
            return h;
        }

        public Task<NativeHandle> LoadMeshAsync(string path, CancellationToken ct = default)
            => Task.Run(() => { ct.ThrowIfCancellationRequested(); return LoadMesh(path); }, ct);

        public unsafe NativeHandle CreateMeshFromArrays(ReadOnlySpan<double> verticesXYZ, ReadOnlySpan<int> triIndices)
        {
            if (verticesXYZ.Length % 3 != 0)
                throw new ArgumentException("verticesXYZ length must be multiple of 3 (x,y,z per vertex).", nameof(verticesXYZ));
            if (triIndices.Length % 3 != 0)
                throw new ArgumentException("triIndices length must be multiple of 3 (triangle indices).", nameof(triIndices));

            fixed (double* v = verticesXYZ)
            fixed (int* ti = triIndices)
            {
                var h = Native.create_mesh_from_arrays(v, verticesXYZ.Length / 3, ti, triIndices.Length / 3);
                if (h is null || h.IsInvalid) ThrowLastError("pao_create_mesh_from_arrays failed");
                return h;
            }
        }

        public void Preprocess(NativeHandle mesh)
        {
            if (!Native.preprocess(mesh)) ThrowLastError("pao_preprocess failed");
        }

        public void Align(NativeHandle src, NativeHandle dst, AlignParams p)
        {
            if (!Native.align(src, dst, p)) ThrowLastError("pao_align failed");
        }

        public NativeHandle PaoCut(NativeHandle mesh, PaoParams p)
        {
            var outMesh = Native.pao_cut(mesh, p);
            if (outMesh is null || outMesh.IsInvalid) ThrowLastError("pao_pao_cut failed");
            return outMesh;
        }

        public Task<NativeHandle> DeaSolveAsync(NativeHandle mesh, DeaParams p, CancellationToken ct = default)
            => Task.Run(() =>
            {
                using var cancel = PinCancelFlag(ct);
                var h = Native.dea_solve(mesh, p, cancel.Ptr);
                if (h is null || h.IsInvalid) ThrowLastError("pao_dea_solve failed");
                return h;
            }, ct);

        public double[] GetScalarField(NativeHandle result)
        {
            if (!Native.get_scalar_field_info(result, out var n) || n <= 0)
                ThrowLastError("pao_get_scalar_field_info failed or empty");
            var arr = new double[n];
            unsafe
            {
                fixed (double* dst = arr)
                {
                    if (!Native.copy_scalar_field(result, dst, n))
                        ThrowLastError("pao_copy_scalar_field failed");
                }
            }
            return arr;
        }

        public bool AttachRenderTarget(IntPtr nativeSurface) => Native.attach_render_target(nativeSurface);
        public void RenderFrame() => Native.render_frame();

        // ---------- Helpers ----------
        private static void EnsureFile(string path)
        {
            if (!File.Exists(path))
                throw new FileNotFoundException("File not found", path);
        }

        [DoesNotReturn]
        private static void ThrowLastError(string prefix)
        {
            var ptr = Native.get_last_error();
            var msg = Utf8ToStringAllowNull(ptr) ?? "unknown error";
            throw new InvalidOperationException($"{prefix}: {msg}");
        }

        private sealed class CancelFlagScope : IDisposable
        {
            private GCHandle _handle;   // pinned boxed int
            public IntPtr Ptr => _handle.AddrOfPinnedObject();

            public CancelFlagScope(CancellationToken ct)
            {
                // 0 = continue, 1 = cancel
                var boxed = 0;
                _handle = GCHandle.Alloc(boxed, GCHandleType.Pinned);

                if (ct.CanBeCanceled)
                {
                    // flip the pinned int when token is canceled
                    ct.Register(() =>
                    {
                        unsafe
                        {
                            *(int*)_handle.AddrOfPinnedObject() = 1;
                        }
                    });
                }
            }

            public void Dispose()
            {
                if (_handle.IsAllocated) _handle.Free();
            }
        }


        private CancelFlagScope PinCancelFlag(CancellationToken ct) => new CancelFlagScope(ct);


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static string Utf8ToString(IntPtr p) =>
            Marshal.PtrToStringUTF8(p) ?? string.Empty;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static string? Utf8ToStringAllowNull(IntPtr p) =>
            p == IntPtr.Zero ? null : Marshal.PtrToStringUTF8(p);
    }
}
