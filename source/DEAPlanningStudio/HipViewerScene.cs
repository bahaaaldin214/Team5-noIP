#nullable enable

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
using DEAPlanningStudio.Behaviors;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices; // for Unsafe.SizeOf

namespace DEAPlanningStudio
{
    public class HipViewerScene : Scene
    {
        // key = some model id (path or logical name)
        private readonly Dictionary<string, Entity> _models = new();
        private readonly Dictionary<string, Material> _originalMaterials = new();
        private readonly ConcurrentQueue<Action> _pendingSceneActions = new();
        private OrbitCameraBehavior _orbit = null!;

        // --- THE FIX: Shared Reference Coordinates ---
        // These lock the entire scene's scale and center to the first loaded model
        private Vector3? _globalCenter = null;
        private float _globalScale = 1.0f;

        protected override void CreateScene()
        {
            base.CreateScene();

            // Camera
            var cameraEntity = CreateCamera();
            this.Managers.EntityManager.Add(cameraEntity);
        }

        protected override void Update(TimeSpan gameTime)
        {
            while (_pendingSceneActions.TryDequeue(out var action))
            {
                try
                {
                    action();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[HipViewerScene] queued action failed: {ex.Message}");
                }
            }

            base.Update(gameTime);
        }

        // PUBLIC API: called from MAUI / background logic
        public void AddOrUpdateModel(string key, string stlPath)
        {
            EnqueueSceneAction(() => AddOrUpdateModelCore(key, stlPath));
        }

        public void RemoveModel(string key)
        {
            EnqueueSceneAction(() => RemoveModelCore(key));
        }

        public void ClearAllModels()
        {
            EnqueueSceneAction(() =>
            {
                foreach (var key in _models.Keys.ToList())
                {
                    RemoveModelCore(key);
                }

                _globalCenter = null;
                _globalScale = 1.0f;
            });
        }

        public void ReloadModel(string key, string stlPath)
        {
            EnqueueSceneAction(() => AddOrUpdateModelCore(key, stlPath));
        }

        public void SetModelVisible(string key, bool visible)
        {
            EnqueueSceneAction(() =>
            {
                if (_models.TryGetValue(key, out var entity))
                {
                    entity.IsEnabled = visible;
                }
            });
        }

        private string? _highlightedKey = null;
        private bool? _isLeftSideOperative = null;

        public void HighlightModel(string? highlightedKey)
        {
            _highlightedKey = highlightedKey;
            EnqueueSceneAction(ApplyAllVisualStates);
        }

        public void SetOperativeSide(bool isLeft)
        {
            _isLeftSideOperative = isLeft;
            EnqueueSceneAction(ApplyAllVisualStates);
        }

        private void ApplyAllVisualStates()
        {
            var assetsService = Application.Current.Container.Resolve<AssetsService>();
            
            foreach (var kvp in _models)
            {
                var key = kvp.Key;
                var root = kvp.Value;
                var meshComp = root.FindComponentInChildren<MeshComponent>();
                var meshEntity = meshComp?.Owner ?? root;
                var materialComp = meshEntity.FindComponent<MaterialComponent>();

                if (materialComp == null) continue;
                if (!_originalMaterials.TryGetValue(key, out var original)) continue;

                Material materialToApply;

                if (key == _highlightedKey)
                {
                    // FOCUS: Yellow tint
                    materialToApply = original.Clone();
                    var decorator = new StandardMaterial(materialToApply);
                    decorator.BaseColor = new Color(1.0f, 1.0f, 0.4f, 1.0f); // Soft yellow
                }
                else
                {
                    bool isLeftMesh = key.StartsWith("Left", StringComparison.OrdinalIgnoreCase);
                    bool isRightMesh = key.StartsWith("Right", StringComparison.OrdinalIgnoreCase);

                    bool isNonOperative = false;
                    if (_isLeftSideOperative.HasValue)
                    {
                        if (_isLeftSideOperative.Value && isRightMesh) isNonOperative = true;
                        if (!_isLeftSideOperative.Value && isLeftMesh) isNonOperative = true;
                    }

                    if (isNonOperative)
                    {
                        // NON-OPERATIVE: Pink tint (as requested: 'slight red overlay exactly as we have now')
                        materialToApply = original.Clone();
                        var decorator = new StandardMaterial(materialToApply);
                        decorator.BaseColor = new Color(1.0f, 0.85f, 0.85f, 1.0f);
                    }
                    else
                    {
                        // OPERATIVE / NORMAL
                        materialToApply = original;
                    }
                }

                materialComp.Material = materialToApply;
            }
        }

        public void SetModelCenter(string key, Vector3 center)
        {
            EnqueueSceneAction(() =>
            {
                if (!_models.TryGetValue(key, out var entity) || _globalCenter == null)
                {
                    return;
                }

                var transform = entity.FindComponent<Transform3D>() ?? entity.FindComponentInChildren<Transform3D>();
                if (transform != null)
                {
                    // The mesh vertices were built as: (Vertex - _globalCenter) * _globalScale
                    // To set a NEW center 'C' in STL space, the translation 'T' in Evergine space should be:
                    // T = (C - _globalCenter) * _globalScale
                    transform.Position = (center - _globalCenter.Value) * _globalScale;
                }
            });
        }

        public void ShowOnlyModels(IEnumerable<string>? keysToShow)
        {
            var keysSnapshot = keysToShow?.ToList();
            EnqueueSceneAction(() => ShowOnlyModelsCore(keysSnapshot));
        }

        private void EnqueueSceneAction(Action action)
        {
            _pendingSceneActions.Enqueue(action);
        }

        private void AddOrUpdateModelCore(string key, string stlPath)
        {
            RemoveModelCore(key);

            var stl = StlLoader.LoadBinary(stlPath);

            // Lock in the coordinate system based on the very first STL loaded
            if (_globalCenter == null)
            {
                _globalCenter = stl.Center;
                float radius = stl.Radius;
                if (radius < 1f) radius = 1f;
                _globalScale = 1.0f / radius;
            }

            // Build the mesh using the SHARED center and scale to maintain perfect relative alignment
            var mesh = BuildMeshFromStl(stl, _globalCenter.Value, _globalScale);

            var assetsService = Application.Current.Container.Resolve<AssetsService>();
            var model = new Model(key, mesh);

            var root = model.InstantiateModelHierarchy(key, assetsService);

            // Register it in the scene
            this.Managers.EntityManager.Add(root);

            var materialComp = root.FindComponentInChildren<MaterialComponent>();
            Material material;

            if (materialComp != null && materialComp.Material != null)
            {
                material = materialComp.Material;
            }
            else
            {
                Effect standardEffect = assetsService.Load<Effect>(EvergineContent.Effects.StandardEffect);
                material = new Material(standardEffect);
                
                // Find the entity that actually has the mesh to add material and physics
                var meshComp = root.FindComponentInChildren<MeshComponent>();
                var meshEntity = meshComp?.Owner ?? root;
                
                meshEntity.AddComponent(new MaterialComponent() { Material = material });
                
                // Add physics body + collider on the mesh entity
                meshEntity
                    .AddComponent(new StaticBody3D())  // physics body
                    .AddComponent(new BoxCollider3D()); // collider (fits mesh extents by default)
            }

            RenderLayerDescription layer = assetsService.Load<RenderLayerDescription>(EvergineContent.RenderLayers.Opaque);
            material.LayerDescription = layer;
            
            _originalMaterials[key] = material;
            _models[key] = root;
            ApplyAllVisualStates();
        }

        private void RemoveModelCore(string key)
        {
            if (_models.TryGetValue(key, out var entity))
            {
                this.Managers.EntityManager.Remove(entity);
                _models.Remove(key);
                _originalMaterials.Remove(key);
            }
        }

        private void ShowOnlyModelsCore(IEnumerable<string>? keysToShow)
        {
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

        private Mesh BuildMeshFromStl(StlModel model, Vector3 referenceCenter, float referenceScale)
        {
            var graphicsContext = Application.Current.Container.Resolve<GraphicsContext>();

            int vertexCount = model.Vertices.Count;
            if (vertexCount == 0)
                throw new InvalidOperationException("STL has no vertices.");

            var vertexData = new VertexPositionNormal[vertexCount * 2];

            Vector3 min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            Vector3 max = new Vector3(float.MinValue, float.MinValue, float.MinValue);

            int outIndex = 0;

            for (int i = 0; i < vertexCount; i += 3)
            {
                // Align relative to the global center, and scale down uniformly
                Vector3 pos0 = (model.Vertices[i] - referenceCenter) * referenceScale;
                Vector3 pos1 = (model.Vertices[i + 1] - referenceCenter) * referenceScale;
                Vector3 pos2 = (model.Vertices[i + 2] - referenceCenter) * referenceScale;

                Vector3 normal = model.Normals[i];
                if (normal.LengthSquared() < 1e-8f)
                {
                    Vector3 side1 = pos2 - pos0;
                    Vector3 side2 = pos1 - pos0;
                    normal = Vector3.Cross(side1, side2);
                    normal.Normalize();
                }
                else
                {
                    normal.Normalize();
                }

                // front face
                vertexData[outIndex++] = new VertexPositionNormal(pos0, normal);
                vertexData[outIndex++] = new VertexPositionNormal(pos2, normal);
                vertexData[outIndex++] = new VertexPositionNormal(pos1, normal);

                // back face
                vertexData[outIndex++] = new VertexPositionNormal(pos0, -normal);
                vertexData[outIndex++] = new VertexPositionNormal(pos1, -normal);
                vertexData[outIndex++] = new VertexPositionNormal(pos2, -normal);

                min = Vector3.Min(min, Vector3.Min(pos0, Vector3.Min(pos1, pos2)));
                max = Vector3.Max(max, Vector3.Max(pos0, Vector3.Max(pos1, pos2)));
            }

            var vbDesc = new BufferDescription
            {
                SizeInBytes = (uint)(Unsafe.SizeOf<VertexPositionNormal>() * vertexData.Length),
                Flags = BufferFlags.ShaderResource | BufferFlags.VertexBuffer,
                Usage = ResourceUsage.Default
            };

            Evergine.Common.Graphics.Buffer vBuffer =
                graphicsContext.Factory.CreateBuffer(vertexData, ref vbDesc);

            var vertexBuffer = new VertexBuffer(vBuffer, VertexPositionNormal.VertexFormat);

            int primitiveCount = vertexData.Length / 3;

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
                    NearPlane = 0.05f,
                    FarPlane = 1000f,
                })
                .AddComponent(_orbit = new OrbitCameraBehavior
                {
                    Target = Vector3.Zero,
                    Distance = 3.5f, // Standard distance. The objects are now size ~1.0
                });

            var lightEntity = new Entity()
                .AddComponent(new Transform3D
                {
                    Position = new Vector3(0, 0, 0)
                })
                .AddComponent(new DirectionalLight());

            cameraEntity.AddChild(lightEntity);

            return cameraEntity;
        }
    }
}

