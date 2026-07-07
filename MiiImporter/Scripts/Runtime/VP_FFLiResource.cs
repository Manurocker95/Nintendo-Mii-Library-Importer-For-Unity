using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace VirtualPhenix.Nintendo
{
    public sealed class VP_FFLiResource
    {
        public const uint MagicFFRA = 0x46465241; // "FFRA"

        public uint Magic { get; private set; }
        public uint Version { get; private set; }
        public uint UncompressedSize { get; private set; }

        public VP_FFLiPartsInfo[] Textures { get; private set; }
        public VP_FFLiPartsInfo[] Shapes { get; private set; }
        public uint[] TextureBufferSizes { get; private set; }
        public uint[] ShapeBufferSizes { get; private set; }
        public bool Loaded { get; private set; }

        private readonly byte[] m_data;

        private VP_FFLiResource(byte[] data, int textureCount, int shapeCount)
        {
            if (data == null || data.Length < 0x14)
            {
                Loaded = false;
                Debug.LogError("Invalid FFRA data.");
                return;
            }

            m_data = data;

            VP_FFLiBinaryReader r = new VP_FFLiBinaryReader(data);
            Magic = r.ReadUInt32BE();
            Version = r.ReadUInt32BE();
            r.Skip(4);
            UncompressedSize = r.ReadUInt32BE();
            r.Skip(4);

            if (Magic != MagicFFRA)
            {
                Loaded = false;
                Debug.LogError("Invalid FFRA magic: 0x" + Magic.ToString("X8"));
                return;
            }

            TextureBufferSizes = new uint[0x2C / 4];
            for (int i = 0; i < TextureBufferSizes.Length; i++)
                TextureBufferSizes[i] = r.ReadUInt32BE();

            Textures = ReadPartsInfo(r, textureCount);

            ShapeBufferSizes = new uint[0x30 / 4];
            for (int i = 0; i < ShapeBufferSizes.Length; i++)
                ShapeBufferSizes[i] = r.ReadUInt32BE();

            Shapes = ReadPartsInfo(r, shapeCount);

            Loaded = true;

#if UNITY_EDITOR
            Debug.Log("[FFL] Parsed FFRA. textureCount=" + textureCount +
                " shapeCount=" + shapeCount +
                " textureHeaderEnd=0x" + (0x14 + 0x2C + textureCount * 16).ToString("X") +
                " shapeHeaderEnd=0x" + (0x14 + 0x2C + textureCount * 16 + 0x30 + shapeCount * 16).ToString("X") +
                " fileSize=0x" + data.Length.ToString("X"));
#endif
        }

        public static VP_FFLiResource Parse(byte[] data, int textureCount, int shapeCount)
        {
            return new VP_FFLiResource(data, textureCount, shapeCount);
        }

        public static VP_FFLiResource LoadFromFile(string path, int textureCount, int shapeCount)
        {
            return Parse(File.ReadAllBytes(path), textureCount, shapeCount);
        }

        private static VP_FFLiPartsInfo[] ReadPartsInfo(VP_FFLiBinaryReader r, int count)
        {
            VP_FFLiPartsInfo[] parts = new VP_FFLiPartsInfo[count];
            for (int i = 0; i < count; i++)
            {
                VP_FFLiPartsInfo p = new VP_FFLiPartsInfo();
                p.Offset = r.ReadUInt32BE();
                p.UncompressedSize = r.ReadUInt32BE();
                p.CompressedSize = r.ReadUInt32BE();
                p.Unknown1 = r.ReadByte();
                p.Flags = r.ReadByte();
                p.Unknown2 = r.ReadByte();
                p.Compression = r.ReadByte();
                parts[i] = p;
            }
            return parts;
        }

        public byte[] GetResourceData(bool shape, int index)
        {
            VP_FFLiPartsInfo[] table = shape ? Shapes : Textures;
            if (table == null || index < 0 || index >= table.Length)
                return null;

            VP_FFLiPartsInfo p = table[index];
            if (p.Offset == 0 || p.UncompressedSize == 0)
                return null;

            if (p.Offset >= m_data.Length)
            {
#if UNITY_EDITOR
                Debug.LogWarning("[FFL] " + (shape ? "shape" : "texture") + " " + index + " has invalid offset: " + p.Offset + " fileSize=" + m_data.Length);
#endif
                return null;
            }

            bool isUncompressed = (p.Compression == 5 || p.Compression > 100);

            uint wantedSize = isUncompressed ? p.UncompressedSize : p.CompressedSize;
            if (wantedSize == 0)
                wantedSize = p.UncompressedSize;

            int available = m_data.Length - (int)p.Offset;
            int readSize = wantedSize > int.MaxValue ? available : (int)wantedSize;
            if (readSize > available)
            {
#if UNITY_EDITOR
                Debug.LogWarning("[FFL] " + (shape ? "shape" : "texture") + " " + index + " size clipped. offset=" + p.Offset + " wanted=" + wantedSize + " available=" + available);
#endif
                readSize = available;
            }

            if (readSize <= 0)
                return null;

            byte[] raw = new byte[readSize];
            Buffer.BlockCopy(m_data, (int)p.Offset, raw, 0, readSize);

            if (isUncompressed)
                return raw;

            byte[] decompressed = TryDecompressZlib(raw, (int)p.UncompressedSize);
            if (decompressed == null || decompressed.Length == 0)
            {
#if UNITY_EDITOR
                Debug.LogWarning("[FFL] zlib decompress failed for " + (shape ? "shape" : "texture") + " " + index +
                    ": offset=" + p.Offset + " comp=" + p.CompressedSize + " uncomp=" + p.UncompressedSize +
                    " compression=" + p.Compression);
#endif
                return null;
            }

            if (p.UncompressedSize > 0 && decompressed.Length != (int)p.UncompressedSize)
            {
#if UNITY_EDITOR
                Debug.LogWarning("[FFL] zlib size mismatch for " + (shape ? "shape" : "texture") + " " + index +
                    ": expected=" + p.UncompressedSize + " got=" + decompressed.Length);
#endif
            }

            return decompressed;
        }

        public VP_FFLiResourceShape GetShape(int index)
        {
            byte[] data = GetResourceData(true, index);
            if (data == null || data.Length == 0)
                return null;
            return new VP_FFLiResourceShape(data);
        }

        public VP_FFLiResourceTexture GetTexture(int index)
        {
            byte[] data = GetResourceData(false, index);
            if (data == null || data.Length == 0)
                return null;
            return new VP_FFLiResourceTexture(data);
        }

        private static byte[] TryDecompressZlib(byte[] zlibData, int expectedSize)
        {
            if (zlibData == null || zlibData.Length < 6)
                return null;

            try
            {
                using (MemoryStream input = new MemoryStream(zlibData, 2, zlibData.Length - 6))
                using (System.IO.Compression.DeflateStream deflate =
                    new System.IO.Compression.DeflateStream(input, System.IO.Compression.CompressionMode.Decompress))
                using (MemoryStream output = new MemoryStream(expectedSize > 0 ? expectedSize : 4096))
                {
                    byte[] buffer = new byte[4096];
                    int read;

                    while ((read = deflate.Read(buffer, 0, buffer.Length)) > 0)
                        output.Write(buffer, 0, read);

                    return output.ToArray();
                }
            }
            catch (Exception e)
            {
#if UNITY_EDITOR
                Debug.LogWarning("[FFL] DeflateStream failed: " + e.Message);
#endif
                return null;
            }
        }

        private static byte[] TryDeflate(byte[] data, int offset, int count, int expectedSize)
        {
            try
            {
                using (MemoryStream input = new MemoryStream(data, offset, count))
                using (DeflateStream ds = new DeflateStream(input, CompressionMode.Decompress))
                using (MemoryStream output = expectedSize > 0 ? new MemoryStream(expectedSize) : new MemoryStream())
                {
                    byte[] buffer = new byte[4096];
                    while (true)
                    {
                        int read = ds.Read(buffer, 0, buffer.Length);
                        if (read <= 0)
                            break;
                        output.Write(buffer, 0, read);
                    }
                    return output.ToArray();
                }
            }
            catch
            {
                return null;
            }
        }
    }

    public struct VP_FFLiPartsInfo
    {
        public uint Offset;
        public uint UncompressedSize;
        public uint CompressedSize;
        public byte Unknown1;
        public byte Flags;
        public byte Unknown2;
        public byte Compression;
    }

    internal sealed class VP_FFLiBinaryReader
    {
        private readonly byte[] m_data;
        private int m_pos;

        public VP_FFLiBinaryReader(byte[] data)
        {
            m_data = data;
            m_pos = 0;
        }

        public int Position { get { return m_pos; } set { m_pos = value; } }

        public void Skip(int count) { m_pos += count; }
        public byte ReadByte() { return m_data[m_pos++]; }

        public ushort ReadUInt16BE()
        {
            ushort v = (ushort)((m_data[m_pos] << 8) | m_data[m_pos + 1]);
            m_pos += 2;
            return v;
        }

        public uint ReadUInt32BE()
        {
            uint v = ((uint)m_data[m_pos] << 24) | ((uint)m_data[m_pos + 1] << 16) | ((uint)m_data[m_pos + 2] << 8) | m_data[m_pos + 3];
            m_pos += 4;
            return v;
        }

        public float ReadFloat32BE()
        {
            byte[] b = new byte[4];
            b[0] = m_data[m_pos + 3];
            b[1] = m_data[m_pos + 2];
            b[2] = m_data[m_pos + 1];
            b[3] = m_data[m_pos];
            m_pos += 4;
            return BitConverter.ToSingle(b, 0);
        }
    }
}
