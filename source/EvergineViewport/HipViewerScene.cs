using Evergine.Common.Graphics;
using Evergine.Common.Graphics.VertexFormats;
using Evergine.Components.Graphics3D;
using Evergine.Framework;
using Evergine.Framework.Graphics;
using Evergine.Framework.Graphics.Effects;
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


            var mesh = BuildMeshFromStl(stl);


            var assetsService = Application.Current.Container.Resolve<AssetsService>();
            var model = new Model(key, mesh);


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

            var materialComp = meshEntity.FindComponentInChildren<MaterialComponent>();
            Material material;

            if (materialComp != null && materialComp.Material != null)
            {
                material = materialComp.Material;
            }
            else
            {
                Effect standardEffect = assetsService.Load<Effect>(EvergineContent.Effects.StandardEffect);
                material = new Material(standardEffect);

  

                meshEntity.AddComponent(new MaterialComponent() { Material = material });
            }

            // Ensure the Opaque layer is applied in BOTH cases so depth testing works
            RenderLayerDescription layer = assetsService.Load<RenderLayerDescription>(EvergineContent.RenderLayers.Opaque);
            material.LayerDescription = layer;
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

            // Inside BuildMeshFromStl
            for (int i = 0; i < vertexCount; i += 3)
            {
                var v0 = model.Vertices[i];
                var v1 = model.Vertices[i + 1];
                var v2 = model.Vertices[i + 2];

                // Calculate Face Normal
                Vector3 side1 = new Vector3(v1.X - v0.X, v1.Y - v0.Y, v1.Z - v0.Z);
                Vector3 side2 = new Vector3(v2.X - v0.X, v2.Y - v0.Y, v2.Z - v0.Z);
                Vector3 normal = Vector3.Cross(side1, side2);
                normal.Normalize();

                // Calculate final transformed positions
                Vector3 pos0 = (v0 - center) * invRadius;
                Vector3 pos1 = (v1 - center) * invRadius;
                Vector3 pos2 = (v2 - center) * invRadius;

                // UPDATE BOUNDING BOX MIN/MAX
                min = Vector3.Min(min, Vector3.Min(pos0, Vector3.Min(pos1, pos2)));
                max = Vector3.Max(max, Vector3.Max(pos0, Vector3.Max(pos1, pos2)));

                // Assign data
                vertexData[i] = new VertexPositionNormal(pos0, normal);
                vertexData[i + 1] = new VertexPositionNormal(pos1, normal);
                vertexData[i + 2] = new VertexPositionNormal(pos2, normal);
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
                    NearPlane = 0.1f,
                    FarPlane = 1000f,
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
