using Silk.NET.OpenGL;
using Silk.NET.Windowing;
using Silk.NET.Input;
using Silk.NET.Maths;
using System;
using System.Numerics;

namespace HipViewerSilk
{
    public class Viewer
    {
        private static IWindow? _window;
        private static GL? _gl;
        private static IKeyboard? _keyboard;

        private static uint _vao, _vbo;
        private static uint _shader;
        private static int _vertexCount;

        // === ORBIT CAMERA STATE ===
        private static float _yaw = 45f;      // rotation around Y (degrees)
        private static float _pitch = -20f;    // rotation around X (degrees)
        private static float _zoom = 4f;     // distance from origin (after normalization)

        // raw model info (from STL – world units)
        private static Vector3 _rawCenter = Vector3.Zero;
        private static float _rawRadius = 1f;

        // mouse tracking
        private static Vector2 _lastMouse;
        private static bool _leftHeld = false;

        // New camera controls
        private static bool _rightHeld = false;      // for panning
        private static Vector3 _panOffset = Vector3.Zero; // pan in world space


        private static float ClampPitch(float pDeg)
        {
            // keep camera from flipping over the top
            return Math.Clamp(pDeg, -80f, 80f);
        }

        public static void RunViewer()
        {
            var opts = WindowOptions.Default with
            {
                Size = new Vector2D<int>(1280, 900),
                Title = "Hip Viewer (Silk.NET)"
            };

            _window = Window.Create(opts);
            _window.Load += OnLoad!;
            _window.Update += OnUpdate!;
            _window.Render += OnRender!;
            _window.Closing += OnClose!;

            _window.Run();
        }

        // ------------------------------------------------
        // LOAD
        // ------------------------------------------------
        private static void OnLoad()
        {
            _gl = _window!.CreateOpenGL();

            // basic GL state
            _gl.Enable(GLEnum.DepthTest);
            _gl.Disable(GLEnum.CullFace);

            Console.Write("Enter STL path: ");
            string? path = Console.ReadLine()?.Trim();

            if (!string.IsNullOrEmpty(path))
            {
                var model = StlLoader.LoadBinary(path);

                _rawCenter = model.Center;
                _rawRadius = model.Radius;

                Console.WriteLine("==== STL LOADED ====");
                Console.WriteLine($"Triangles: {model.Vertices.Count / 3}");
                Console.WriteLine($"Vertices:  {model.Vertices.Count}");
                Console.WriteLine($"Center:    {_rawCenter}");
                Console.WriteLine($"Radius:    {_rawRadius}");
                Console.WriteLine("====================");

                float[] vertexData = BuildPositionsAndNormals(model);

                Console.WriteLine("FIRST 12 NORMALIZED VERTICES + NORMALS:");
                for (int i = 0; i < 12; i++)
                {
                    int p = i * 6;
                    Console.WriteLine(
                        $"v{i}: pos=({vertexData[p]}, {vertexData[p+1]}, {vertexData[p+2]}) " +
                        $"norm=({vertexData[p+3]}, {vertexData[p+4]}, {vertexData[p+5]})"
                    );
                }

                _vertexCount = vertexData.Length / 6;
                Console.WriteLine($"DEBUG: vertexCount (normalized) = {_vertexCount}");

                // ---- VAO & VBO ----
                _vao = _gl.GenVertexArray();
                _gl.BindVertexArray(_vao);

                _vbo = _gl.GenBuffer();
                _gl.BindBuffer(GLEnum.ArrayBuffer, _vbo);

                _gl.BufferData<float>(GLEnum.ArrayBuffer, vertexData, GLEnum.StaticDraw);

                unsafe
                {
                // position attribute — layout(location = 0)
                _gl.VertexAttribPointer(0, 3, GLEnum.Float, false, 6 * sizeof(float), (void*)0);
                _gl.EnableVertexAttribArray(0);

                // normal attribute — layout(location = 1)
                _gl.VertexAttribPointer(1, 3, GLEnum.Float, false, 6 * sizeof(float), (void*)(3 * sizeof(float)));
                _gl.EnableVertexAttribArray(1);
                }

                _shader = CreateShader();
            }
            else
            {
                Console.WriteLine("No STL path entered. Viewer will show only a blank screen.");
            }

            SetupInput();
        }

        // ------------------------------------------------
        // INPUT
        // ------------------------------------------------
        private static void SetupInput()
        {
            var input = _window!.CreateInput();

            if (input.Keyboards.Count > 0)
                _keyboard = input.Keyboards[0];

            foreach (var m in input.Mice)
            {
                m.MouseDown += (mouse, btn) =>
                {
                    if (btn == MouseButton.Left)  _leftHeld  = true;
                    if (btn == MouseButton.Right) _rightHeld = true;
                    _lastMouse = mouse.Position;
                };

                m.MouseUp += (mouse, btn) =>
                {
                    if (btn == MouseButton.Left)  _leftHeld  = false;
                    if (btn == MouseButton.Right) _rightHeld = false;
                };

                m.MouseMove += (mouse, pos) =>
                {
                    Vector2 delta = pos - _lastMouse;
                    _lastMouse = pos;

                    // Rotate
                    if (_leftHeld)
                    {
                        _yaw   += delta.X * 0.3f;
                        _pitch -= delta.Y * 0.3f;
                        _pitch  = ClampPitch(_pitch);
                    }

                    // Pan
                    if (_rightHeld)
                    {
                        float panSpeed = 0.002f * _zoom;
                        _panOffset.X -= delta.X * panSpeed;
                        _panOffset.Y += delta.Y * panSpeed;
                    }
                };

                // Zoom
                m.Scroll += (mouse, scroll) =>
                {
                    _zoom *= (float)Math.Pow(0.9, scroll.Y);
                    _zoom = Math.Clamp(_zoom, 0.5f, 50f);
                };
            }
        }


        // ------------------------------------------------
        // UPDATE
        // ------------------------------------------------
        private static void OnUpdate(double dt)
        {
            if (_keyboard is not null && _keyboard.IsKeyPressed(Key.Escape))
                _window!.Close();
        }



        // ------------------------------------------------
        // RENDER
        // ------------------------------------------------
        private static void OnRender(double dt)
        {
            if (_gl is null) return;

            _gl.ClearColor(0.1f, 0.1f, 0.12f, 1f);
            _gl.Clear((uint)(GLEnum.ColorBufferBit | GLEnum.DepthBufferBit));

            if (_vertexCount == 0)
                return;

            _gl.UseProgram(_shader);

            // --- Projection ---
            float aspect = _window!.FramebufferSize.X / (float)_window.FramebufferSize.Y;
            Matrix4x4 proj = Matrix4x4.CreatePerspectiveFieldOfView(
                MathF.PI / 4f,
                aspect,
                0.01f,
                1000f);

            // --- Orbit camera ---
            float yawRad   = MathF.PI * _yaw   / 180f;
            float pitchRad = MathF.PI * _pitch / 180f;

            Vector3 dir = new(
                MathF.Cos(pitchRad) * MathF.Sin(yawRad),
                MathF.Sin(pitchRad),
                MathF.Cos(pitchRad) * MathF.Cos(yawRad)
            );

            Vector3 cam = dir * _zoom;

            // apply panning offset
            Vector3 target = _panOffset;
            cam += target;

            Vector3 up = Vector3.UnitY;

            Matrix4x4 view = Matrix4x4.CreateLookAt(cam, target, up);

            Matrix4x4 model = Matrix4x4.Identity;   // model already normalized to unit-ish sphere

            int lp = _gl.GetUniformLocation(_shader, "uLightPos");
            _gl.Uniform3(lp, new Vector3(2f, 2f, 2f));

            int vp = _gl.GetUniformLocation(_shader, "uViewPos");
            _gl.Uniform3(vp, cam);

            // Upload uniforms
            SetMat4("uProjection", proj);
            SetMat4("uView", view);
            SetMat4("uModel", model);

            // Bind our STL VAO
            _gl.BindVertexArray(_vao);

            // =========================
            // 1) DRAW ALL VERTS AS POINTS
            // =========================
            _gl.PointSize(2f);  // try 2–5 if you want it chunkier
            _gl.DrawArrays(GLEnum.Points, 0, (uint)_vertexCount);

            // =========================
            // 2) DRAW TRIANGLES ON TOP
            // =========================
            // Optional: wireframe so you can see structure
            _gl.PolygonMode(GLEnum.FrontAndBack, GLEnum.Line);
            _gl.DrawArrays(GLEnum.Triangles, 0, (uint)_vertexCount);
            _gl.PolygonMode(GLEnum.FrontAndBack, GLEnum.Fill);
        }


        // ------------------------------------------------
        // CLOSE
        // ------------------------------------------------
        private static void OnClose()
        {
            if (_gl is null) return;

            if (_shader != 0) _gl.DeleteProgram(_shader);
            if (_vbo    != 0) _gl.DeleteBuffer(_vbo);
            if (_vao    != 0) _gl.DeleteVertexArray(_vao);
        }

        // ------------------------------------------------
        // SHADERS
        // ------------------------------------------------
        private static uint CreateShader()
        {
            string vs = @"
#version 330 core
layout(location = 0) in vec3 inPos;
layout(location = 1) in vec3 inNormal;

uniform mat4 uProjection;
uniform mat4 uView;
uniform mat4 uModel;

out vec3 vNormal;
out vec3 vWorldPos;

void main()
{
    vec4 worldPos = uModel * vec4(inPos, 1.0);
    vWorldPos = worldPos.xyz;

    vNormal = mat3(transpose(inverse(uModel))) * inNormal;

    gl_Position = uProjection * uView * worldPos;
}
";

            string fs = @"
#version 330 core

in vec3 vNormal;
in vec3 vWorldPos;

out vec4 FragColor;

uniform vec3 uLightPos;
uniform vec3 uViewPos;

void main()
{
    vec3 N = normalize(vNormal);
    vec3 L = normalize(uLightPos - vWorldPos);
    vec3 V = normalize(uViewPos - vWorldPos);
    vec3 H = normalize(L + V);

    float diff = max(dot(N, L), 0.0);
    float spec = pow(max(dot(N, H), 0.0), 32.0);

    vec3 baseColor = vec3(1.0, 0.5, 0.2);

    vec3 ambient  = 0.2 * baseColor;
    vec3 diffuse  = diff * baseColor;
    vec3 specular = spec * vec3(1.0);

    FragColor = vec4(ambient + diffuse + specular, 1.0);
}
";

            uint vert = CompileShader(vs, ShaderType.VertexShader);
            uint frag = CompileShader(fs, ShaderType.FragmentShader);

            uint prog = _gl!.CreateProgram();
            _gl.AttachShader(prog, vert);
            _gl.AttachShader(prog, frag);
            _gl.LinkProgram(prog);

            _gl.GetProgram(prog, GLEnum.LinkStatus, out int linked);
            if (linked == 0)
            {
                string log = _gl.GetProgramInfoLog(prog);
                Console.WriteLine("PROGRAM LINK ERROR:\n" + log);
            }

            _gl.DeleteShader(vert);
            _gl.DeleteShader(frag);

            return prog;
        }

        private static uint CompileShader(string src, ShaderType type)
        {
            uint id = _gl!.CreateShader(type);
            _gl.ShaderSource(id, src);
            _gl.CompileShader(id);

            _gl.GetShader(id, GLEnum.CompileStatus, out int status);
            if (status == 0)
            {
                string log = _gl.GetShaderInfoLog(id);
                Console.WriteLine($"SHADER COMPILE ERROR ({type}):\n{log}");
            }

            return id;
        }

        private static void SetMat4(string name, Matrix4x4 mat)
        {
            int loc = _gl!.GetUniformLocation(_shader, name);
            if (loc == -1) return;

            unsafe
            {
                _gl.UniformMatrix4(loc, 1, false, (float*)&mat);
            }
        }

        // private static void SetMat4(string name, Matrix4x4 mat)
        // {
        //     int loc = _gl!.GetUniformLocation(_shader, name);
        //     if (loc == -1) return;

        //     Span<float> data = stackalloc float[16]
        //     {
        //         mat.M11, mat.M21, mat.M31, mat.M41,
        //         mat.M12, mat.M22, mat.M32, mat.M42,
        //         mat.M13, mat.M23, mat.M33, mat.M43,
        //         mat.M14, mat.M24, mat.M34, mat.M44
        //     };

        //     _gl.UniformMatrix4(loc, 1, false, data);
        // }


        // ------------------------------------------------
        // BUILD NORMALIZED POSITIONS
        // ------------------------------------------------
        /// <summary>
        /// Returns positions in *normalized* space:
        ///    p_norm = (p - center) / radius
        /// So the model fits roughly inside a unit sphere centered at the origin.
        /// </summary>
        private static float[] BuildPositionsAndNormals(StlModel m)
        {
            int count = m.Vertices.Count;  // one vertex per list entry
            float[] data = new float[count * 6]; // pos(3) + normal(3)

            for (int i = 0; i < count; i++)
            {
                Vector3 v = (m.Vertices[i] - m.Center) / m.Radius;

                // STL stores 1 normal per triangle,
                // so normal index = i / 3
                Vector3 n = m.Normals[i / 3];

                int baseIdx = i * 6;

                data[baseIdx + 0] = v.X;
                data[baseIdx + 1] = v.Y;
                data[baseIdx + 2] = v.Z;

                data[baseIdx + 3] = n.X;
                data[baseIdx + 4] = n.Y;
                data[baseIdx + 5] = n.Z;
            }

            return data;
        }

    }
}
