using UnityEngine;

namespace VirtualPhenix.Nintendo
{
    public sealed class VP_FFLiResourceTexture
    {
        private readonly byte[] m_data;

        public uint MipmapOffset { get; private set; }
        public int Width { get; private set; }
        public int Height { get; private set; }
        public byte MipmapCount { get; private set; }
        public byte Format { get; private set; }

        public VP_FFLiResourceTexture(byte[] data)
        {
            m_data = data;
            int footer = data.Length - 0xC;
            VP_FFLiBinaryReader r = new VP_FFLiBinaryReader(data);
            r.Position = footer;
            MipmapOffset = r.ReadUInt32BE();
            Width = r.ReadUInt16BE();
            Height = r.ReadUInt16BE();
            MipmapCount = r.ReadByte();
            Format = r.ReadByte();
        }

        public Color32[] GetPixels()
        {
            int count = Width * Height;
            Color32[] colors = new Color32[count];

            if (Format == 0)
            {
                for (int i = 0; i < count && i < m_data.Length; i++)
                {
                    byte l = m_data[i];
                    colors[i] = new Color32(l, l, l, 255);
                }
            }
            else if (Format == 1)
            {
                for (int i = 0; i < count; i++)
                {
                    int p = i * 2;
                    if (p + 1 >= m_data.Length)
                        break;
                    byte l = m_data[p];
                    byte a = m_data[p + 1];
                    colors[i] = new Color32(l, l, l, a);
                }
            }
            else if (Format == 2)
            {
                for (int i = 0; i < count; i++)
                {
                    int p = i * 4;
                    if (p + 3 >= m_data.Length)
                        break;
                    colors[i] = new Color32(m_data[p], m_data[p + 1], m_data[p + 2], m_data[p + 3]);
                }
            }
            else
            {
                Debug.LogWarning("Unknown FFL texture format: " + Format);
            }

            return colors;
        }

        public Texture2D ToTexture2D(string name, bool pointFilter, bool noMipmaps)
        {
            Texture2D tex = new Texture2D(Width, Height, TextureFormat.RGBA32, !noMipmaps);
            tex.name = name;
            tex.SetPixels32(GetPixels());
            tex.Apply(!noMipmaps, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = pointFilter ? FilterMode.Point : FilterMode.Bilinear;
            return tex;
        }
    }
}
