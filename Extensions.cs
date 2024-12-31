using FrostySdk.Ebx;
using SharpDX;
using PathfindingPluginNamespace.ArrayExtensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using FrostySdk.IO;
using PathfindingPluginNamespace.NavMeshFormat;

namespace PathfindingPluginNamespace
{
    public static class Extensions
    {
        public static Vector3 ReadVec3(this NativeReader reader, Endian inEndian = Endian.Little)
        {
            return new Vector3(reader.ReadFloat(inEndian), reader.ReadFloat(inEndian), reader.ReadFloat(inEndian));
        }
        public static BoundingBox ReadBBox(this NativeReader reader, Endian inEndian = Endian.Little)
        {
            BoundingBox bbox = new BoundingBox(reader.ReadVec3(inEndian), reader.ReadVec3(inEndian));
            return bbox;
        }

        public static void Write(this NativeWriter writer, float value, Endian inEndian = Endian.Little)
        {
            if (inEndian == Endian.Big)
            {
                byte[] buffer = BitConverter.GetBytes(value);
                uint temp = (uint)((buffer[3] << 0) | (buffer[2] << 8) | (buffer[1] << 16) | (buffer[0] << 24));
                writer.Write(temp);
            }
            else
            {
                writer.Write(value);
            }
        }
        public static void Write(this NativeWriter writer, Vector3 value, Endian inEndian = Endian.Little)
        {
            writer.Write(value.X, inEndian);
            writer.Write(value.Y, inEndian);
            writer.Write(value.Z, inEndian);
        }
        public static void Write(this NativeWriter writer, BoundingBox value, Endian inEndian = Endian.Little)
        {
            writer.Write(value.Minimum, inEndian);
            writer.Write(value.Maximum, inEndian);
        }
        public static Vector3 PerpendicularPointTo(this Vector3 vec3, Vector3 lineStart, Vector3 lineEnd)
        {
            Vector3 lineDirection = (lineEnd - lineStart);
            lineDirection.Normalize();
            Vector3 pointToLineStart = (vec3 - lineStart);
            float distanceFromStartToPerpendicularPoint = Vector3.Dot(pointToLineStart, lineDirection);
            Vector3 perpendicularPoint = lineStart + (lineDirection * distanceFromStartToPerpendicularPoint);

            return perpendicularPoint;
        }
        private static readonly MethodInfo CloneMethod = typeof(Object).GetMethod("MemberwiseClone", BindingFlags.NonPublic | BindingFlags.Instance);

        public static bool IsPrimitive(this Type type)
        {
            if (type == typeof(String)) return true;
            return (type.IsValueType & type.IsPrimitive);
        }

        public static Object Copy(this Object originalObject)
        {
            return InternalCopy(originalObject, new Dictionary<Object, Object>(new ReferenceEqualityComparer()));
        }
        private static Object InternalCopy(Object originalObject, IDictionary<Object, Object> visited)
        {
            if (originalObject == null) return null;
            var typeToReflect = originalObject.GetType();
            if (IsPrimitive(typeToReflect)) return originalObject;
            if (visited.ContainsKey(originalObject)) return visited[originalObject];
            if (typeof(Delegate).IsAssignableFrom(typeToReflect)) return null;
            var cloneObject = CloneMethod.Invoke(originalObject, null);
            if (typeToReflect.IsArray)
            {
                var arrayType = typeToReflect.GetElementType();
                if (IsPrimitive(arrayType) == false)
                {
                    Array clonedArray = (Array)cloneObject;
                    clonedArray.ForEach((array, indices) => array.SetValue(InternalCopy(clonedArray.GetValue(indices), visited), indices));
                }

            }
            visited.Add(originalObject, cloneObject);
            CopyFields(originalObject, visited, cloneObject, typeToReflect);
            RecursiveCopyBaseTypePrivateFields(originalObject, visited, cloneObject, typeToReflect);
            return cloneObject;
        }

        private static void RecursiveCopyBaseTypePrivateFields(object originalObject, IDictionary<object, object> visited, object cloneObject, Type typeToReflect)
        {
            if (typeToReflect.BaseType != null)
            {
                RecursiveCopyBaseTypePrivateFields(originalObject, visited, cloneObject, typeToReflect.BaseType);
                CopyFields(originalObject, visited, cloneObject, typeToReflect.BaseType, BindingFlags.Instance | BindingFlags.NonPublic, info => info.IsPrivate);
            }
        }

        private static void CopyFields(object originalObject, IDictionary<object, object> visited, object cloneObject, Type typeToReflect, BindingFlags bindingFlags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.FlattenHierarchy, Func<FieldInfo, bool> filter = null)
        {
            foreach (FieldInfo fieldInfo in typeToReflect.GetFields(bindingFlags))
            {
                if (filter != null && filter(fieldInfo) == false) continue;
                if (IsPrimitive(fieldInfo.FieldType)) continue;
                var originalFieldValue = fieldInfo.GetValue(originalObject);
                var clonedFieldValue = InternalCopy(originalFieldValue, visited);
                fieldInfo.SetValue(cloneObject, clonedFieldValue);
            }
        }
        public static T Copy<T>(this T original)
        {
            return (T)Copy((Object)original);
        }

        public static Dictionary<Axis, float> GetBboxStandardDeviations(this List<BoundingBox> list ) 
        {
            float GetStandardDeviation(Axis axis)
            {
                List<float> points = new List<float>();
                foreach(BoundingBox box in list)
                {
                    switch (axis)
                    {
                        case Axis.X:
                            points.Add((box.Maximum.X + box.Minimum.X) / 2);
                            break;
                        case Axis.Y:
                            points.Add((box.Maximum.Y + box.Minimum.Y) / 2);
                            break;
                        case Axis.Z:
                            points.Add((box.Maximum.Z + box.Minimum.Z) / 2);
                            break;
                    }
                }
                float mean = points.Sum() / points.Count();
                float sumOfSquares = points.Select(x => (x - mean) * (x - mean)).Sum();
                return (float)Math.Sqrt(sumOfSquares / points.Count());
            }
            return new Dictionary<Axis, float>() {
                {Axis.X, GetStandardDeviation(Axis.X)},
                {Axis.Y, GetStandardDeviation(Axis.Y)},
                {Axis.Z, GetStandardDeviation(Axis.Z)}
            };
        }
    }

    public class ReferenceEqualityComparer : EqualityComparer<Object>
    {
        public override bool Equals(object x, object y)
        {
            return ReferenceEquals(x, y);
        }
        public override int GetHashCode(object obj)
        {
            if (obj == null) return 0;
            return obj.GetHashCode();
        }
    }

    namespace ArrayExtensions
    {
        public static class ArrayExtensions
        {
            public static void ForEach(this Array array, Action<Array, int[]> action)
            {
                if (array.LongLength == 0) return;
                ArrayTraverse walker = new ArrayTraverse(array);
                do action(array, walker.Position);
                while (walker.Step());
            }
        }

        internal class ArrayTraverse
        {
            public int[] Position;
            private int[] maxLengths;

            public ArrayTraverse(Array array)
            {
                maxLengths = new int[array.Rank];
                for (int i = 0; i < array.Rank; ++i)
                {
                    maxLengths[i] = array.GetLength(i) - 1;
                }
                Position = new int[array.Rank];
            }

            public bool Step()
            {
                for (int i = 0; i < Position.Length; ++i)
                {
                    if (Position[i] < maxLengths[i])
                    {
                        Position[i]++;
                        for (int j = 0; j < i; j++)
                        {
                            Position[j] = 0;
                        }
                        return true;
                    }
                }
                return false;
            }
        }
    }
}