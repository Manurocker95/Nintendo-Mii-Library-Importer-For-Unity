using System.IO;
using UnityEngine;

namespace VirtualPhenix.Nintendo
{
    public static class VP_FFLiRuntimeBuilder
    {
        public static GameObject CreateSkinnedShapeObject(
            VP_FFLiResource resource,
            int shapeIndex,
            int textureIndex,
            Material materialTemplate,
            VP_FFLiMeshBuildSettings meshSettings)
        {
            if (resource == null)
                return null;

            VP_FFLiResourceShape shape = resource.GetShape(shapeIndex);
            if (shape == null)
                return null;

            GameObject root = new GameObject("FFL_Shape_" + shapeIndex);
            GameObject bone = new GameObject("RootBone");
            bone.transform.parent = root.transform;
            bone.transform.localPosition = Vector3.zero;
            bone.transform.localRotation = Quaternion.identity;
            bone.transform.localScale = Vector3.one;

            SkinnedMeshRenderer smr = root.AddComponent<SkinnedMeshRenderer>();
            Mesh mesh = shape.ToUnityMesh("shape_" + shapeIndex, meshSettings);
            ApplySingleBoneSkin(mesh, bone.transform);

            smr.sharedMesh = mesh;
            smr.rootBone = bone.transform;
            smr.bones = new Transform[] { bone.transform };

            Material mat = materialTemplate != null ? new Material(materialTemplate) : new Material(Shader.Find("Diffuse"));
            VP_FFLiResourceTexture texRes = resource.GetTexture(textureIndex);
            if (texRes != null)
                mat.mainTexture = texRes.ToTexture2D("tex_" + textureIndex, true, true);
            smr.sharedMaterial = mat;

            return root;
        }

        public static VP_FFLiResource LoadFromBytes(byte[] data, int textureCount, int shapeCount)
        {
            return VP_FFLiResource.Parse(data, textureCount, shapeCount);
        }

        public static VP_FFLiResource LoadFromFile(string path, int textureCount, int shapeCount)
        {
            return VP_FFLiResource.Parse(File.ReadAllBytes(path), textureCount, shapeCount);
        }

        public static void ApplySingleBoneSkin(Mesh mesh, Transform bone)
        {
            if (mesh == null || bone == null)
                return;

            int count = mesh.vertexCount;
            BoneWeight[] weights = new BoneWeight[count];
            for (int i = 0; i < count; i++)
            {
                BoneWeight bw = new BoneWeight();
                bw.boneIndex0 = 0;
                bw.weight0 = 1.0f;
                weights[i] = bw;
            }

            mesh.boneWeights = weights;
            mesh.bindposes = new Matrix4x4[] { bone.worldToLocalMatrix };
        }
    }
}
