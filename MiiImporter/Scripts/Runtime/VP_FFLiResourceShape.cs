using System;
using UnityEngine;

namespace VirtualPhenix.Nintendo
{
    public sealed class VP_FFLiResourceShape
    {
        private readonly byte[] m_data;
        private readonly uint[] m_offsets = new uint[6];
        private readonly uint[] m_lengths = new uint[6];

        public int VertexCount { get { return (int)(m_lengths[0] / 16); } }
        public int FaceCount { get { return (int)(m_lengths[5] / 3); } }

        public bool HasValidGeometry
        {
            get
            {
                return m_data != null && m_data.Length > 0 &&
                    m_offsets[0] != 0 && m_lengths[0] != 0 &&
                    m_offsets[5] != 0 && m_lengths[5] != 0 &&
                    m_offsets[0] < m_data.Length && m_offsets[5] < m_data.Length &&
                    m_lengths[0] % 16 == 0;
            }
        }

        public VP_FFLiResourceShape(byte[] data)
        {
            m_data = data;
            VP_FFLiBinaryReader r = new VP_FFLiBinaryReader(data);
            for (int i = 0; i < 6; i++)
                m_offsets[i] = r.ReadUInt32BE();
            for (int i = 0; i < 6; i++)
                m_lengths[i] = r.ReadUInt32BE();
        }

        public byte[] GetSection(int index)
        {
            int offset;
            int length;

            if (index < 6)
            {
                offset = (int)m_offsets[index];
                length = (int)m_lengths[index];
                if (index == 5)
                    length *= 2;
            }
            else if (index == 6)
            {
                offset = 0x48;
                length = 0x24;
            }
            else if (index == 7)
            {
                offset = 0x48;
                length = 0x48;
            }
            else if (index == 8)
            {
                offset = 0x30;
                length = 0x18;
            }
            else
            {
                return new byte[0];
            }

            if (offset < 0 || offset >= m_data.Length || length <= 0)
                return new byte[0];

            if (offset + length > m_data.Length)
                length = m_data.Length - offset;

            byte[] result = new byte[length];
            Buffer.BlockCopy(m_data, offset, result, 0, length);
            return result;
        }

        public Vector3[] GetVertices(float scale, bool swapYZ, bool invertX)
        {
            byte[] section = GetSection(0);
            int count = section.Length / 16;
            Vector3[] vertices = new Vector3[count];
            VP_FFLiBinaryReader r = new VP_FFLiBinaryReader(section);

            for (int i = 0; i < count; i++)
            {
                float x = r.ReadFloat32BE();
                float y = r.ReadFloat32BE();
                float z = r.ReadFloat32BE();
                r.ReadFloat32BE(); // w

                if (invertX)
                    x = -x;

                if (swapYZ)
                    vertices[i] = new Vector3(x * scale, z * scale, y * scale);
                else
                    vertices[i] = new Vector3(x * scale, y * scale, z * scale);
            }
            return vertices;
        }

        public Vector2[] GetTexCoords(bool pythonVFix)
        {
            byte[] section = GetSection(2);
            int count = section.Length / 8;
            Vector2[] uvs = new Vector2[count];
            VP_FFLiBinaryReader r = new VP_FFLiBinaryReader(section);

            for (int i = 0; i < count; i++)
            {
                float u = r.ReadFloat32BE();
                float v = r.ReadFloat32BE();
                if (pythonVFix)
                    v = v - 1.0f;
                uvs[i] = new Vector2(u, v);
            }
            return uvs;
        }

        public Color32[] GetVertexColors()
        {
            byte[] section = GetSection(4);
            int count = section.Length / 4;
            Color32[] colors = new Color32[count];
            for (int i = 0; i < count; i++)
            {
                int p = i * 4;
                // Python reads >u4 then GLB writes byteswapped. For Unity, RGBA byte order is the useful visual default.
                colors[i] = new Color32(section[p], section[p + 1], section[p + 2], section[p + 3]);
            }
            return colors;
        }

        public int[] GetTriangles(bool reverseWinding)
        {
            byte[] section = GetSection(5);
            int indexCount = section.Length / 2;
            int triCount = indexCount / 3;
            int[] triangles = new int[triCount * 3];

            for (int i = 0; i < triCount; i++)
            {
                int p = i * 6;
                int a = (section[p] << 8) | section[p + 1];
                int b = (section[p + 2] << 8) | section[p + 3];
                int c = (section[p + 4] << 8) | section[p + 5];

                int t = i * 3;
                if (reverseWinding)
                {
                    triangles[t] = a;
                    triangles[t + 1] = c;
                    triangles[t + 2] = b;
                }
                else
                {
                    triangles[t] = a;
                    triangles[t + 1] = b;
                    triangles[t + 2] = c;
                }
            }
            return triangles;
        }

        private static bool ValidateTriangleIndices(int[] triangles, int vertexCount, string name)
        {
            if (triangles == null || triangles.Length == 0 || vertexCount <= 0)
                return false;

            for (int i = 0; i < triangles.Length; i++)
            {
                if (triangles[i] < 0 || triangles[i] >= vertexCount)
                {
                    Debug.LogWarning("[FFL] " + name + " has triangle index out of range: " + triangles[i] + " vertexCount=" + vertexCount);
                    return false;
                }
            }
            return true;
        }

        public Mesh ToUnityMesh(string name, VP_FFLiMeshBuildSettings settings)
        {
            if (settings == null)
                settings = new VP_FFLiMeshBuildSettings();

            Mesh mesh = new Mesh();
            mesh.name = name;
            Vector3[] vertices = GetVertices(settings.Scale, settings.SwapYZ, settings.InvertX);
            mesh.vertices = vertices;

            Debug.Log(string.Format(
                "[FFL] {0} offsets/lengths: vOff={1} vLen={2} uvOff={3} uvLen={4} colOff={5} colLen={6} triOff={7} triLen={8} | verts={9}",
                name,
                m_offsets[0], m_lengths[0],
                m_offsets[2], m_lengths[2],
                m_offsets[4], m_lengths[4],
                m_offsets[5], m_lengths[5],
                vertices != null ? vertices.Length : 0
            ));

            Vector2[] uvs = GetTexCoords(settings.PythonVFix);
            if (uvs != null && uvs.Length == vertices.Length)
                mesh.uv = uvs;

            Color32[] colors = GetVertexColors();
            if (colors != null && colors.Length == vertices.Length)
                mesh.colors32 = colors;

            int[] triangles = GetTriangles(settings.ReverseWinding);

            Debug.Log(string.Format(
                "[FFL] {0} result: verts={1}, uvs={2}, colors={3}, triIndices={4}, tris={5}",
                name,
                vertices != null ? vertices.Length : 0,
                uvs != null ? uvs.Length : 0,
                colors != null ? colors.Length : 0,
                triangles != null ? triangles.Length : 0,
                triangles != null ? triangles.Length / 3 : 0
            ));

            if (ValidateTriangleIndices(triangles, vertices != null ? vertices.Length : 0, name))
                mesh.triangles = triangles;

            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    [Serializable]
    public sealed class VP_FFLiMeshBuildSettings
    {
        public float Scale = 0.01f;
        public bool SwapYZ = false;
        public bool InvertX = false;
        public bool ReverseWinding = false;
        public bool PythonVFix = true;
    }
}
