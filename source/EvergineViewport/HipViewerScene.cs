using Evergine.Common.Graphics;
using Evergine.Common.Graphics.VertexFormats;
using Evergine.Components.Graphics3D;
using Evergine.Framework;
using Evergine.Framework.Graphics;
using Evergine.Framework.Graphics.Materials;
using Evergine.Framework.Physics3D;
using Evergine.Framework.Services;
using Evergine.Mathematics;
using EvergineViewport.Behaviors;
using System;
using System.Collections.Generic;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices; // for Unsafe.SizeOf

namespace EvergineViewport
{
    public class HipViewerScene : Scene
    {
        // key = some model id (path or logical name)
        private readonly Dictionary<string, Entity> _models = new();
        private OrbitCameraBehavior _orbit;

        protected override void CreateScene()
        {
            base.CreateScene();

            // Camera
            var cameraEntity = CreateCamera();
            this.Managers.EntityManager.Add(cameraEntity);

            // Light
            var lightEntity = CreateLight();
            this.Managers.EntityManager.Add(lightEntity);
        }

        // PUBLIC API: called from MAUI / background logic
        public void AddOrUpdateModel(string key, string stlPath)
        {
            var stl = StlLoader.LoadBinary(stlPath);

            // 2) Build mesh
            var mesh = BuildMeshFromStl(stl);

            // 3) Wrap in Model
            var assetsService = Application.Current.Container.Resolve<AssetsService>();
            var model = new Model(key, mesh);

            // 4) Instantiate the hierarchy
            var root = model.InstantiateModelHierarchy(key, assetsService);

            // Register it in the scene
            this.Managers.EntityManager.Add(root);

            // Find the entity that actually has the mesh
            var meshComp = root.FindComponentInChildren<MeshComponent>();
            var meshEntity = meshComp?.Owner ?? root;

            // Add physics body + collider on the mesh entity
            meshEntity
                .AddComponent(new StaticBody3D())  // physics body
                .AddComponent(new BoxCollider3D()); // collider (fits mesh extents by default)


            _models[key] = meshEntity;

           
        }

        public void RemoveModel(string key)
        {
            if (_models.TryGetValue(key, out var entity))
            {
                this.Managers.EntityManager.Remove(entity);
                _models.Remove(key);
            }
        }

        public void ReloadModel(string key, string stlPath)
        {
            AddOrUpdateModel(key, stlPath);
        }

        /// <summary>
        /// Show or hide a single loaded model by its key.
        /// The key is the role name used when the mesh was loaded
        /// (e.g. "OpPelvis", "OpFemur"). Silently does nothing if
        /// the key doesn't exist yet.
        /// </summary>
        public void SetModelVisible(string key, bool visible)
        {
            if (_models.TryGetValue(key, out var entity))
                entity.IsEnabled = visible;
        }

        /// <summary>
        /// Hide every loaded model, then show only the ones whose
        /// keys are in <paramref name="keysToShow"/>.
        ///
        /// Pass null (or an empty collection) to make ALL models visible.
        ///
        /// Called by MainPage.AdvanceToStep() each time the pipeline
        /// moves to a new step, so the 3D viewer always shows exactly
        /// the meshes relevant to the current step.
        /// </summary>
        public void ShowOnlyModels(IEnumerable<string> keysToShow)
        {
            // null means "show everything"
            if (keysToShow == null)
            {
                foreach (var kvp in _models)
                    kvp.Value.IsEnabled = true;
                return;
            }

            var showSet = new HashSet<string>(keysToShow);
            foreach (var kvp in _models)
                kvp.Value.IsEnabled = showSet.Contains(kvp.Key);
        }

        // ----------------------------------------------------
        // Helpers
        // ----------------------------------------------------

        private Mesh BuildMeshFromStl(StlModel model)
        {
            var graphicsContext = Application.Current.Container.Resolve<GraphicsContext>();

            int vertexCount = model.Vertices.Count;
            if (vertexCount == 0)
                throw new InvalidOperationException("STL has no vertices.");

            // --- build vertex array ---
            var vertexData = new VertexPositionNormal[vertexCount];

            var center = model.Center;
            float invRadius = 1.0f / model.Radius;

            // also track aabb while we loop
            Vector3 min = new(float.MaxValue);
            Vector3 max = new(float.MinValue);

            for (int i = 0; i < vertexCount; i++)
            {
                var p = model.Vertices[i];
                var n = model.Normals[i];

                var pNorm = (p - center) * invRadius;
                var pos = new Vector3(pNorm.X, pNorm.Y, pNorm.Z);
                var norm = new Vector3(n.X, n.Y, n.Z);

                vertexData[i] = new VertexPositionNormal(pos, norm);

                min = Vector3.Min(min, pos);
                max = Vector3.Max(max, pos);
            }

            // --- vertex buffer only (no index buffer) ---
            var vbDesc = new BufferDescription
            {
                SizeInBytes = (uint)(Unsafe.SizeOf<VertexPositionNormal>() * vertexData.Length),
                Flags = BufferFlags.ShaderResource | BufferFlags.VertexBuffer,
                Usage = ResourceUsage.Default
            };

            Evergine.Common.Graphics.Buffer vBuffer = graphicsContext.Factory.CreateBuffer(vertexData, ref vbDesc);

            // use the whole buffer
            var vertexBuffer = new VertexBuffer(vBuffer, VertexPositionNormal.VertexFormat);

            // non-indexed TriangleList: primitiveCount = vertexCount / 3
            int primitiveCount = vertexCount / 3;

            Mesh mesh = new Mesh(new[] { vertexBuffer }, PrimitiveTopology.TriangleList, primitiveCount, vertexOffset: 0)
            {
                BoundingBox = new BoundingBox(min, max)
            };


            return mesh;
        }

        private Entity CreateCamera()
        {
            var cameraEntity = new Entity()
                .AddComponent(new Transform3D())
                .AddComponent(new Camera3D
                {
                    BackgroundColor = Color.CornflowerBlue,
                })
                .AddComponent(_orbit = new OrbitCameraBehavior
                {
                    Target = Vector3.Zero, // temporary, we’ll update from STL
                    Distance = 4f,
                });

            return cameraEntity;
        }

        private Entity CreateLight()
        {
            return new Entity()
                .AddComponent(new Transform3D
                {
                    Position = new Vector3(3, 4, 5)
                })
                .AddComponent(new DirectionalLight());
        }
    }
}
