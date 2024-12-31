
using Frosty.Core;
using FrostySdk.Ebx;
using FrostySdk.IO;
using SharpDX;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading.Tasks;
using PathfindingPluginNamespace;
using System.Security.Cryptography;
using System.Runtime;
using System.Collections;
using Frosty.Core.Windows;
using System.Numerics;
using Vector3 = SharpDX.Vector3;

namespace PathfindingPluginNamespace.NavMeshFormat
{

    public class ImportVertex
    {
        public Vector3 Location;
        public ImportVertex(Vector3 location)
        {
            Location = location;
        }

        private const float epsilon = 0.0000000000001f; // Adjust this tolerance as needed

        //public bool ApproximatelyEqual(ImportVertex altVertex)
        //{
        //    return Vector3.Distance(Location, altVertex.Location) <= epsilon; 
        //}

        //public override bool Equals(object obj)
        //{
        //    return ApproximatelyEqual((ImportVertex)obj);
        //}
    }

    public class ImportEdge
    {
        public Vector3 Vertex1;
        public Vector3 Vertex2;

        public (Vector3, Vector3) VertexOrdered;


        public List<ImportFace> PairedImportFaces = new List<ImportFace>();
        public List<int> PairedImportIndexs = new List<int>();

        public List<Area> PairedRealAreas = new List<Area>();
        public List<Edge> PairedRealEdges = new List<Edge>();


        public override bool Equals(object obj)
        {
            ImportEdge altEdge = (ImportEdge)obj;
            return altEdge.VertexOrdered.Item1 == VertexOrdered.Item1 && VertexOrdered.Item2 == altEdge.VertexOrdered.Item2;
        }
        public ImportEdge(Vector3 vertex1, Vector3 vertex2, ImportFace srcFace)
        {
            Vertex1 = vertex1;
            Vertex2 = vertex2;
            
            List<Vector3> vertexs = new List<Vector3>() { vertex1, vertex2};
            vertexs = vertexs.OrderBy(v => v.X).OrderBy(v => v.Y).OrderBy(v => v.Z).ToList();
            VertexOrdered = (vertexs[0], vertexs[1]);

            PairedImportFaces = new List<ImportFace>() { srcFace };
        }
    }

    public class ImportFace
    {
        public List<Vector3> Vertices = new List<Vector3>();

        public override bool Equals(object obj)
        {
            ImportFace altFace = (ImportFace)obj;
            if (altFace.Vertices.Count() != Vertices.Count())
                return false;


            foreach (Vector3 vertex in Vertices)
            {
                if (!altFace.Vertices.Contains(vertex))
                    return false;
            }
            return true;
        }
        public ImportFace(List<Vector3> vertices)
        {
            Vertices = vertices;
        }
    }
}
