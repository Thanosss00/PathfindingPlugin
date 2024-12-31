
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

        public bool ApproximatelyEqual(ImportVertex altVertex)
        {
            return Math.Abs(Location.X - altVertex.Location.X) < epsilon &&
                   Math.Abs(Location.Y - altVertex.Location.Y) < epsilon &&
                   Math.Abs(Location.Z - altVertex.Location.Z) < epsilon;
        }

        public override bool Equals(object obj)
        {
            return ApproximatelyEqual((ImportVertex)obj);
        }
    }

    public class ImportEdge
    {
        public ImportVertex Vertex1;
        public ImportVertex Vertex2;
        public List<ImportFace> PairedImportFaces = new List<ImportFace>();
        public List<int> PairedImportIndexs = new List<int>();

        public List<Area> PairedRealAreas = new List<Area>();
        public List<Edge> PairedRealEdges = new List<Edge>();


        public override bool Equals(object obj)
        {
            ImportEdge altEdge = (ImportEdge)obj;
            return (Vertex1 == altEdge.Vertex1 && Vertex2 == altEdge.Vertex2) || (Vertex2 == altEdge.Vertex1 && Vertex1 == altEdge.Vertex2);
        }
        public ImportEdge(ImportVertex vertex1, ImportVertex vertex2, ImportFace srcFace)
        {
            Vertex1 = vertex1;
            Vertex2 = vertex2;
            PairedImportFaces = new List<ImportFace>() { srcFace };
        }
    }

    public class ImportFace
    {
        public List<ImportVertex> Vertices = new List<ImportVertex>();

        public override bool Equals(object obj)
        {
            ImportFace altFace = (ImportFace)obj;
            if (altFace.Vertices.Count() != Vertices.Count())
                return false;


            foreach (ImportVertex vertex in Vertices)
            {
                if (!altFace.Vertices.Contains(vertex))
                    return false;
            }
            return true;
        }
        public ImportFace(List<ImportVertex> vertices)
        {
            Vertices = vertices;
        }
    }
}
