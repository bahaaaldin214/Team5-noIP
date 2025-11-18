using System.Numerics;
using System.Collections.Generic;
using System.IO;

namespace HipViewerSilk
{
    public class StlModel
    {
        public List<Vector3> Vertices { get; }
        public List<Vector3> Normals { get; }
        public Vector3 Center { get; }
        public float Radius { get; }

        public StlModel(List<Vector3> v, List<Vector3> n, Vector3 c, float r)
        {
            Vertices = v;
            Normals = n;
            Center = c;
            Radius = r;
        }
    }

    public static class StlLoader
    {
        public static StlModel LoadBinary(string path)
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read);
            using var br = new BinaryReader(fs);

            br.ReadBytes(80); // header
            uint count = br.ReadUInt32();

            List<Vector3> verts = new((int)count * 3);
            List<Vector3> norms = new((int)count * 3);

            Vector3 min = new(float.MaxValue);
            Vector3 max = new(float.MinValue);

            for (int i = 0; i < count; i++)
            {
                float nx = br.ReadSingle();
                float ny = br.ReadSingle();
                float nz = br.ReadSingle();
                Vector3 normal = new(nx, ny, nz);

                Vector3 v1 = ReadVec3(br);
                Vector3 v2 = ReadVec3(br);
                Vector3 v3 = ReadVec3(br);

                br.ReadUInt16(); // attribute byte count

                verts.Add(v1); verts.Add(v2); verts.Add(v3);
                norms.Add(normal); norms.Add(normal); norms.Add(normal);

                min = Vector3.Min(min, v1);
                min = Vector3.Min(min, v2);
                min = Vector3.Min(min, v3);

                max = Vector3.Max(max, v1);
                max = Vector3.Max(max, v2);
                max = Vector3.Max(max, v3);
            }

            Vector3 center = (min + max) / 2f;
            float radius = Vector3.Distance(center, max);
            if (radius < 1e-6f) radius = 1f;

            Console.WriteLine("==== STL LOADED ====");
            Console.WriteLine($"Triangles: {count}");
            Console.WriteLine($"Vertices: {verts.Count}");
            Console.WriteLine($"Bounding box min: {min}");
            Console.WriteLine($"Bounding box max: {max}");
            Console.WriteLine($"Center: {center}");
            Console.WriteLine($"Radius: {radius}");
            Console.WriteLine("====================");

            return new StlModel(verts, norms, center, radius);
        }

        private static Vector3 ReadVec3(BinaryReader br)
        {
            return new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
        }
    }
}
