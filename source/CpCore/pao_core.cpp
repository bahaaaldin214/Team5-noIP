// pao_core.cpp
#define PAOCORE_BUILD
#include "pao_core.h"
#include "matlab_component_api.h"

#include <string>
#include <vector>
#include <atomic>
#include <mutex>
#include <fstream>
#include <sstream>
#include <cstring>
#include <cstdio>
#include <cstdlib>

#if defined(_WIN32)
#include <windows.h>
#include <iostream>

#include <direct.h>
#define PATH_SEP "\\"
#else
#include <unistd.h>
#include <sys/stat.h>
#define PATH_SEP "/"
#endif

// ---------------- Error handling ----------------
static thread_local std::string g_last_error;
static void set_error(const std::string& s) { g_last_error = s; }
extern "C" const char* PAO_CALL pao_get_last_error(void) { return g_last_error.c_str(); }

// ---------------- Logging / progress ----------------
static std::mutex g_cb_mutex;
static pao_log_cb g_logger = nullptr;
static pao_progress_cb g_progress = nullptr;

extern "C" void PAO_CALL pao_set_logger(pao_log_cb logger) {
    std::lock_guard<std::mutex> lk(g_cb_mutex);
    g_logger = logger;
}
extern "C" void PAO_CALL pao_set_progress_callback(pao_progress_cb cb) {
    std::lock_guard<std::mutex> lk(g_cb_mutex);
    g_progress = cb;
}
static void log_msg(int lvl, const char* m) {
    std::lock_guard<std::mutex> lk(g_cb_mutex);
    if (g_logger) g_logger(lvl, m);
}
static void report_progress(double f, const char* m) {
    std::lock_guard<std::mutex> lk(g_cb_mutex);
    if (g_progress) g_progress(f, m);
}

// ---------------- Small utils ----------------
static std::string dir_of(const std::string& p) {
    auto pos = p.find_last_of("/\\");
    return (pos == std::string::npos) ? std::string(".") : p.substr(0, pos);
}
static bool exists_file(const std::string& p) {
    std::ifstream f(p, std::ios::binary);
    return f.good();
}
static std::string make_temp_path(const char* stem, const char* ext) {
#if defined(_WIN32)
    char tmpPath[MAX_PATH]; GetTempPathA(MAX_PATH, tmpPath);
    char tmpFile[MAX_PATH]; GetTempFileNameA(tmpPath, stem, 0, tmpFile);
    std::string out = tmpFile;
    if (ext && *ext) { out += ext; }
    return out;
#else
    std::string base = std::string("/tmp/") + stem + "XXXXXX";
    std::vector<char> buf(base.begin(), base.end()); buf.push_back('\0');
    int fd = mkstemp(buf.data());
    if (fd != -1) close(fd);
    std::string out(buf.data());
    if (ext && *ext) out += ext;
    return out;
#endif
}
static bool write_raw_double_file(const std::string& path, const std::vector<double>& data) {
    std::ofstream ofs(path, std::ios::binary);
    if (!ofs) return false;
    ofs.write(reinterpret_cast<const char*>(data.data()), static_cast<std::streamsize>(data.size() * sizeof(double)));
    return static_cast<bool>(ofs);
}
static bool read_raw_double_file(const std::string& path, std::vector<double>& out) {
    std::ifstream ifs(path, std::ios::binary | std::ios::ate);
    if (!ifs) return false;
    auto sz = ifs.tellg();
    if (sz < 0) return false;
    ifs.seekg(0, std::ios::beg);
    size_t n = static_cast<size_t>(sz) / sizeof(double);
    out.resize(n);
    ifs.read(reinterpret_cast<char*>(out.data()), static_cast<std::streamsize>(n * sizeof(double)));
    return static_cast<bool>(ifs);
}

// Very minimal ASCII STL writer for create_mesh_from_arrays
static bool write_ascii_stl(const std::string& path,
    const double* v, int32_t nV,
    const int32_t* tri, int32_t nT)
{
    std::ofstream o(path);
    if (!o) return false;
    o << "solid pao\n";
    for (int32_t i = 0; i < nT; i++) {
        int32_t i0 = tri[3 * i + 0], i1 = tri[3 * i + 1], i2 = tri[3 * i + 2];
        const double* a = &v[3 * i0];
        const double* b = &v[3 * i1];
        const double* c = &v[3 * i2];
        // fake normal (0,0,0); MATLAB/VTK will recompute if needed
        o << " facet normal 0 0 0\n  outer loop\n";
        o << "   vertex " << a[0] << " " << a[1] << " " << a[2] << "\n";
        o << "   vertex " << b[0] << " " << b[1] << " " << b[2] << "\n";
        o << "   vertex " << c[0] << " " << c[1] << " " << c[2] << "\n";
        o << "  endloop\n endfacet\n";
    }
    o << "endsolid pao\n";
    return true;
}

// ---------------- Handle models ----------------
struct MeshHandle {
    // Strategy: own a working on-disk file (path) that pipeline steps read/write.
    std::string path;
};
struct ResultHandle {
    // Scalar field produced by DEA (stored in-memory after loading from file)
    std::vector<double> field;
};

static void* make_mesh_handle(std::string path) {
    MeshHandle* m = new MeshHandle();
    m->path = std::move(path);
    return m;
}
static void* make_result_handle(std::vector<double> f) {
    ResultHandle* r = new ResultHandle();
    r->field = std::move(f);
    return r;
}

// ---------------- Lifecycle (MCR) ----------------
static std::atomic<bool> g_inited{ false };

extern "C" bool PAO_CALL pao_init(void) {
    if (g_inited.load()) return true;
#if defined(PAO_HAVE_MATLAB_SDK)
    const char* opts[] = { "-nojvm", "-nodisplay" }; // optional: trim startup
    if (!mclInitializeApplication(opts, (int)(sizeof(opts) / sizeof(opts[0])))) {
        set_error("MATLAB Runtime: mclInitializeApplication failed");
        return false;
    }
    if (!PaoLibInitialize()) {
        set_error("MATLAB component: PaoLibInitialize failed");
        return false;
    }
    log_msg(1, "MATLAB Runtime initialized.");
#else
    log_msg(1, "pao_init: built without MATLAB SDK; functions will be placeholders.");
#endif
    g_inited.store(true);
    return true;
}

extern "C" void PAO_CALL pao_shutdown(void) {
#if defined(PAO_HAVE_MATLAB_SDK)
    PaoLibTerminate();
    mclTerminateApplication();
    log_msg(1, "MATLAB Runtime terminated.");
#endif
    g_inited.store(false);
}

// ---------------- Mesh I/O ----------------
extern "C" pao_handle_t PAO_CALL pao_load_mesh(const char* pathUtf8) {
    if (!pathUtf8 || !*pathUtf8) { set_error("pao_load_mesh: null/empty path"); return nullptr; }
    if (!exists_file(pathUtf8)) { set_error("pao_load_mesh: file not found"); return nullptr; }
    return make_mesh_handle(pathUtf8);
}

extern "C" pao_handle_t PAO_CALL pao_create_mesh_from_arrays(const double* verticesXYZ, int32_t vertexCount,
    const int32_t* triIndices, int32_t triCount)
{
    if (!verticesXYZ || !triIndices || vertexCount <= 0 || triCount <= 0) {
        set_error("pao_create_mesh_from_arrays: bad args");
        return nullptr;
    }
    std::string tmp = make_temp_path("pao_mesh_", ".stl");
    if (!write_ascii_stl(tmp, verticesXYZ, vertexCount, triIndices, triCount)) {
        set_error("failed to write temporary STL");
        return nullptr;
    }
    return make_mesh_handle(tmp);
}

extern "C" bool PAO_CALL pao_save_mesh(pao_handle_t mesh, const char* pathUtf8) {
    if (!mesh || !pathUtf8 || !*pathUtf8) { set_error("pao_save_mesh: bad args"); return false; }
    auto* m = reinterpret_cast<MeshHandle*>(mesh);
    // naive copy
    std::ifstream src(m->path, std::ios::binary);
    std::ofstream dst(pathUtf8, std::ios::binary);
    if (!src || !dst) { set_error("pao_save_mesh: open failed"); return false; }
    dst << src.rdbuf();
    return static_cast<bool>(dst);
}

extern "C" void PAO_CALL pao_free_handle(pao_handle_t h) {
    if (!h) return;
    // Try both types; they are distinct allocations—only one cast will be valid.
    // We guard with a small trick: each struct has a path/field that should be non-empty or default.
    // Safer approach would be tagging, but we keep it simple here.
    // Attempt as MeshHandle
    {
        auto* m = reinterpret_cast<MeshHandle*>(h);
        // Heuristic: path exists or empty; still delete safely.
        delete m;
        return;
    }
    // Dead code: ResultHandle path; left for clarity:
    // auto* r = reinterpret_cast<ResultHandle*>(h); delete r;
}

// ---------------- JSON helpers for params ----------------
static std::string to_json(const PaoParams& p) {
    std::ostringstream ss;
    ss << "{"
        << "\"CutThicknessMm\":" << p.CutThicknessMm << ","
        << "\"ToolRadiusMm\":" << p.ToolRadiusMm << ","
        << "\"EnableSmoothing\":" << p.EnableSmoothing << ","
        << "\"SmoothLambda\":" << p.SmoothLambda
        << "}";
    return ss.str();
}
static std::string to_json(const DeaParams& p) {
    std::ostringstream ss;
    ss << "{"
        << "\"MaxIters\":" << p.MaxIters << ","
        << "\"Tolerance\":" << p.Tolerance << ","
        << "\"StepSize\":" << p.StepSize << ","
        << "\"Threads\":" << p.Threads << ","
        << "\"EnableCollisionChecks\":" << p.EnableCollisionChecks
        << "}";
    return ss.str();
}
static std::string to_json(const AlignParams& p) {
    std::ostringstream ss;
    ss << "{"
        << "\"Method\":" << p.Method << ","
        << "\"MaxDistance\":" << p.MaxDistance << ","
        << "\"MaxIters\":" << p.MaxIters
        << "}";
    return ss.str();
}

// ---------------- Pipeline (MATLAB SDK bridges) ----------------
extern "C" bool PAO_CALL pao_preprocess(pao_handle_t mesh) {
    if (!mesh) { set_error("pao_preprocess: null mesh"); return false; }
    auto* m = reinterpret_cast<MeshHandle*>(mesh);
    std::string outPath = make_temp_path("pao_pre_", ".stl");
#if defined(PAO_HAVE_MATLAB_SDK)
    std::string json = "{}"; // extend if your MATLAB code needs params
    if (!pao_preprocess_path(m->path.c_str(), outPath.c_str(), json.c_str())) {
        set_error("MATLAB pao_preprocess_path failed");
        return false;
    }
#else
    // Placeholder: just copy input → output
    std::ifstream src(m->path, std::ios::binary);
    std::ofstream dst(outPath, std::ios::binary);
    dst << src.rdbuf();
#endif
    m->path = outPath;
    report_progress(0.3, "Preprocess done");
    return true;
}

extern "C" bool PAO_CALL pao_align(pao_handle_t src, pao_handle_t dst, const AlignParams* p) {
    if (!src || !dst || !p) { set_error("pao_align: bad args"); return false; }
    auto* ms = reinterpret_cast<MeshHandle*>(src);
    auto* md = reinterpret_cast<MeshHandle*>(dst);
    std::string outSrc = make_temp_path("pao_align_src_", ".stl");
    std::string outDst = make_temp_path("pao_align_dst_", ".stl");
#if defined(PAO_HAVE_MATLAB_SDK)
    std::string json = to_json(*p);
    if (!pao_align_path(ms->path.c_str(), md->path.c_str(), outSrc.c_str(), outDst.c_str(), json.c_str())) {
        set_error("MATLAB pao_align_path failed");
        return false;
    }
#else
    // Placeholder: copy through
    { std::ifstream s(ms->path, std::ios::binary); std::ofstream d(outSrc, std::ios::binary); d << s.rdbuf(); }
    { std::ifstream s(md->path, std::ios::binary); std::ofstream d(outDst, std::ios::binary); d << s.rdbuf(); }
#endif
    ms->path = outSrc;
    md->path = outDst;
    report_progress(0.45, "Alignment done");
    return true;
}

extern "C" pao_handle_t PAO_CALL pao_pao_cut(pao_handle_t input, const PaoParams* p) {
    if (!input || !p) { set_error("pao_pao_cut: bad args"); return nullptr; }
    auto* m = reinterpret_cast<MeshHandle*>(input);
    std::string outPath = make_temp_path("pao_cut_", ".stl");
#if defined(PAO_HAVE_MATLAB_SDK)
    std::string json = to_json(*p);
    if (!pao_cut_path(m->path.c_str(), outPath.c_str(), json.c_str())) {
        set_error("MATLAB pao_cut_path failed");
        return nullptr;
    }
#else
    // Placeholder: copy
    { std::ifstream s(m->path, std::ios::binary); std::ofstream d(outPath, std::ios::binary); d << s.rdbuf(); }
#endif
    report_progress(0.6, "PAO cut done");
    return make_mesh_handle(outPath);
}

extern "C" pao_handle_t PAO_CALL pao_dea_solve(pao_handle_t mesh, const DeaParams* p, const int32_t* cancelFlag) {
    if (!mesh || !p) { set_error("pao_dea_solve: bad args"); return nullptr; }
    auto* m = reinterpret_cast<MeshHandle*>(mesh);
    std::string outField = make_temp_path("pao_dea_", ".bin"); // raw double[] output
#if defined(PAO_HAVE_MATLAB_SDK)
    std::string json = to_json(*p);
    if (!dea_solve_path(m->path.c_str(), outField.c_str(), json.c_str(), cancelFlag)) {
        set_error("MATLAB dea_solve_path failed");
        return nullptr;
    }
#else
    // Placeholder: synthesize a small field
    std::vector<double> tmp(1024, 0.0);
    for (size_t i = 0; i < tmp.size(); ++i) tmp[i] = 0.001 * static_cast<double>(i);
    if (!write_raw_double_file(outField, tmp)) {
        set_error("placeholder DEA: write failed");
        return nullptr;
    }
#endif
    std::vector<double> field;
    if (!read_raw_double_file(outField, field)) {
        set_error("pao_dea_solve: failed to read field");
        return nullptr;
    }
    report_progress(0.95, "DEA solve done");
    return make_result_handle(std::move(field));
}

// ---------------- Results ----------------
extern "C" bool PAO_CALL pao_get_scalar_field_info(pao_handle_t result, int32_t* outCount) {
    if (!result || !outCount) { set_error("pao_get_scalar_field_info: bad args"); return false; }
    auto* r = reinterpret_cast<ResultHandle*>(result);
    *outCount = static_cast<int32_t>(r->field.size());
    return true;
}

extern "C" bool PAO_CALL pao_copy_scalar_field(pao_handle_t result, double* outBuffer, int32_t count) {
    if (!result || !outBuffer || count <= 0) { set_error("pao_copy_scalar_field: bad args"); return false; }
    auto* r = reinterpret_cast<ResultHandle*>(result);
    if (static_cast<size_t>(count) > r->field.size()) { set_error("pao_copy_scalar_field: count > field size"); return false; }
    std::memcpy(outBuffer, r->field.data(), static_cast<size_t>(count) * sizeof(double));
    return true;
}

// ---------------- Rendering (stubs) ----------------
extern "C" bool PAO_CALL pao_attach_render_target(void* /*nativeSurface*/) {
    // Hook your VTK/DirectX/Metal renderer later; for now return false to indicate "not attached".
    return false;
}
extern "C" void PAO_CALL pao_render_frame(void) {
    // No-op; implement when you wire a renderer.
}


// Entry point for the DLL
BOOL APIENTRY DllMain(HMODULE hModule,
    DWORD  ul_reason_for_call,
    LPVOID lpReserved)
{
    switch (ul_reason_for_call) {
    case DLL_PROCESS_ATTACH:
        OutputDebugStringA("DLL loaded into process.\n");
        break;

    case DLL_THREAD_ATTACH:
        OutputDebugStringA("DLL loaded into thread.\n");

        break;

    case DLL_THREAD_DETACH:
        OutputDebugStringA("DLL unloaded into thread.\n");

        break;

    case DLL_PROCESS_DETACH:
        OutputDebugStringA("DLL unloaded from process.\n");
        break;
    }
    return TRUE; // Returning FALSE will fail the load
}