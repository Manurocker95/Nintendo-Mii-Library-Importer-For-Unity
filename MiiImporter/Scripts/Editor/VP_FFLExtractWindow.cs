#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace VirtualPhenix.Nintendo
{
    public sealed class VP_FFLExtractWindow : EditorWindow
    {
        private enum VP_FFLResourcePreset
        {
            FFLResHighMiddle_WiiU,
            AFLResHigh_Miitomo,
            AFLResHigh_2_3_Miitomo
        }

        private string m_resourcePath = "";
        private string m_outputFolder = "Assets/FFLExtracted";
        private VP_FFLResourcePreset m_preset = VP_FFLResourcePreset.AFLResHigh_Miitomo;

        private int m_textureCount = 317;
        private int m_shapeCount = 857;

        private bool m_importShapes = true;
        private bool m_importTextures = true;
        private bool m_createPrefabs = true;
        private bool m_skipInvalidEntries = true;

        private bool m_pointFilter = true;
        private bool m_noMipmaps = true;
        private bool m_pythonVFix = true;
        private bool m_swapYZ;
        private bool m_invertX;
        private bool m_reverseWinding;
        private float m_scale = 0.01f;
        private Shader m_shader;
        private Vector2 m_scroll;

        [MenuItem("VirtualPhenix/CTR/Tools/FFL/Import Mii Data")]
        public static void Open()
        {
            VP_FFLExtractWindow window = GetWindow<VP_FFLExtractWindow>("VP FFL Mii Import");
            window.minSize = new Vector2(420, 520);
            window.Show();
        }

        private void OnEnable()
        {
            if (m_shader == null)
                m_shader = Shader.Find("N3DS/VertexColorTextureMultiply_Lit");
            if (m_shader == null)
                m_shader = Shader.Find("Diffuse");

            ApplyPresetCounts();
        }

        private void OnGUI()
        {
            m_scroll = EditorGUILayout.BeginScrollView(m_scroll);

            EditorGUILayout.LabelField("FFL / AFL Mii Data Importer", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Imports all valid Mii Face Library resource entries into Unity assets. Meshes are created as Mesh assets and optional prefabs with SkinnedMeshRenderer using a single root bone.", MessageType.Info);

            EditorGUILayout.Space();
            DrawPathField();

            m_outputFolder = EditorGUILayout.TextField("Output Folder", m_outputFolder);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Resource Type", EditorStyles.boldLabel);

            EditorGUI.BeginChangeCheck();
            m_preset = (VP_FFLResourcePreset)EditorGUILayout.EnumPopup("FL Type", m_preset);
            if (EditorGUI.EndChangeCheck())
                ApplyPresetCounts();

            EditorGUI.BeginDisabledGroup(true);
            EditorGUILayout.IntField("Texture Count", m_textureCount);
            EditorGUILayout.IntField("Mesh Count", m_shapeCount);
            EditorGUI.EndDisabledGroup();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Import Options", EditorStyles.boldLabel);
            m_importTextures = EditorGUILayout.Toggle("Import Textures", m_importTextures);
            m_importShapes = EditorGUILayout.Toggle("Import Shapes", m_importShapes);
            EditorGUI.BeginDisabledGroup(!m_importShapes);
            m_createPrefabs = EditorGUILayout.Toggle("Create Prefabs", m_createPrefabs);
            EditorGUI.EndDisabledGroup();
            m_skipInvalidEntries = EditorGUILayout.Toggle("Skip Invalid Entries", m_skipInvalidEntries);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Mesh Settings", EditorStyles.boldLabel);
            m_scale = EditorGUILayout.FloatField("Scale", m_scale);
            m_swapYZ = EditorGUILayout.Toggle("Swap Y/Z", m_swapYZ);
            m_invertX = EditorGUILayout.Toggle("Invert X", m_invertX);
            m_reverseWinding = EditorGUILayout.Toggle("Reverse Winding", m_reverseWinding);
            m_pythonVFix = EditorGUILayout.Toggle("Python V Fix (v - 1)", m_pythonVFix);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Texture / Material", EditorStyles.boldLabel);
            m_shader = (Shader)EditorGUILayout.ObjectField("Shader", m_shader, typeof(Shader), false);
            m_pointFilter = EditorGUILayout.Toggle("Point Filter", m_pointFilter);
            m_noMipmaps = EditorGUILayout.Toggle("No Mipmaps", m_noMipmaps);

            EditorGUILayout.Space();

            GUI.enabled = m_importShapes || m_importTextures;
            if (GUILayout.Button("Import Mii Data", GUILayout.Height(38)))
                ImportMiiData();
            GUI.enabled = true;

            EditorGUILayout.EndScrollView();
        }

        private void ApplyPresetCounts()
        {
            switch (m_preset)
            {
                case VP_FFLResourcePreset.FFLResHighMiddle_WiiU:
                    m_textureCount = 317;
                    m_shapeCount = 857;
                    break;

                case VP_FFLResourcePreset.AFLResHigh_Miitomo:
                    m_textureCount = 317;
                    m_shapeCount = 857;
                    break;

                case VP_FFLResourcePreset.AFLResHigh_2_3_Miitomo:
                    m_textureCount = 365;
                    m_shapeCount = 859;
                    break;
            }
        }

        private void DrawPathField()
        {
            EditorGUILayout.LabelField("Input", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            m_resourcePath = EditorGUILayout.TextField("FL .dat", m_resourcePath);
            if (GUILayout.Button("Browse", GUILayout.Width(80)))
            {
                string path = EditorUtility.OpenFilePanel("Select FFL/AFL Mii resource", "", "dat");
                if (!string.IsNullOrEmpty(path))
                    m_resourcePath = path;
            }
            EditorGUILayout.EndHorizontal();
        }

        private VP_FFLiResource LoadResourceOrNull()
        {
            if (string.IsNullOrEmpty(m_resourcePath) || !File.Exists(m_resourcePath))
            {
                EditorUtility.DisplayDialog("FFL Import", "Select a valid FL resource .dat first.", "OK");
                return null;
            }

            try
            {
                ApplyPresetCounts();
                return VP_FFLiResource.LoadFromFile(m_resourcePath, m_textureCount, m_shapeCount);
            }
            catch (Exception e)
            {
                EditorUtility.DisplayDialog("FFL Import Failed", e.ToString(), "OK");
                return null;
            }
        }

        private VP_FFLiMeshBuildSettings GetMeshSettings()
        {
            VP_FFLiMeshBuildSettings settings = new VP_FFLiMeshBuildSettings();
            settings.Scale = m_scale;
            settings.SwapYZ = m_swapYZ;
            settings.InvertX = m_invertX;
            settings.ReverseWinding = m_reverseWinding;
            settings.PythonVFix = m_pythonVFix;
            return settings;
        }

        private void ImportMiiData()
        {
            VP_FFLiResource res = LoadResourceOrNull();
            if (res == null)
                return;

            EnsureFolders();

            int processed = 0;
            int importedTextures = 0;
            int importedShapes = 0;
            int skipped = 0;
            int total = (m_importTextures ? m_textureCount : 0) + (m_importShapes ? m_shapeCount : 0);

            try
            {
                if (m_importTextures)
                {
                    for (int i = 0; i < m_textureCount; i++)
                    {
                        EditorUtility.DisplayProgressBar("Import Mii Data", "Texture " + i, GetProgress(processed, total));
                        Texture2D tex = ImportTexture(res, i);
                        if (tex != null) importedTextures++;
                        else skipped++;
                        processed++;
                    }
                }

                if (m_importShapes)
                {
                    for (int i = 0; i < m_shapeCount; i++)
                    {
                        EditorUtility.DisplayProgressBar("Import Mii Data", "Shape " + i, GetProgress(processed, total));
                        Mesh mesh = ImportShape(res, i, m_createPrefabs);
                        if (mesh != null) importedShapes++;
                        else skipped++;
                        processed++;
                    }
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog(
                "Import Mii Data",
                "Done.\nTextures imported: " + importedTextures +
                "\nShapes imported: " + importedShapes +
                "\nSkipped entries: " + skipped,
                "OK");
        }

        private static float GetProgress(int processed, int total)
        {
            if (total <= 0)
                return 1.0f;

            return Mathf.Clamp01((float)processed / (float)total);
        }

        private void EnsureFolders()
        {
            EnsureAssetFolder(m_outputFolder);
            EnsureAssetFolder(m_outputFolder + "/Meshes");
            EnsureAssetFolder(m_outputFolder + "/Textures");
            EnsureAssetFolder(m_outputFolder + "/Materials");
            EnsureAssetFolder(m_outputFolder + "/Prefabs");
        }

        private static void EnsureAssetFolder(string folder)
        {
            folder = folder.Replace("\\", "/");
            if (AssetDatabase.IsValidFolder(folder))
                return;

            string[] parts = folder.Split('/');
            string current = parts[0];

            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];

                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);

                current = next;
            }
        }
        private Texture2D ImportTexture(VP_FFLiResource res, int index)
        {
            VP_FFLiResourceTexture texRes = res.GetTexture(index);
            if (texRes == null)
                return null;

            Texture2D tex = texRes.ToTexture2D("tex_" + index, false, false);
            if (tex == null)
                return null;

            string pngPath = AssetDatabase.GenerateUniqueAssetPath(
                m_outputFolder + "/Textures/tex_" + index + ".png");

            File.WriteAllBytes(pngPath, tex.EncodeToPNG());

            AssetDatabase.ImportAsset(pngPath, ImportAssetOptions.ForceUpdate);

            TextureImporter importer = AssetImporter.GetAtPath(pngPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = m_pointFilter ? FilterMode.Point : FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;

                AssetDatabase.ImportAsset(pngPath, ImportAssetOptions.ForceUpdate);
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(pngPath);
        }

        private Texture2D ImportTextureAsAsset(VP_FFLiResource res, int index)
        {
            VP_FFLiResourceTexture texRes = res.GetTexture(index);
            if (texRes == null)
            {
                if (!m_skipInvalidEntries)
                    Debug.Log("[FFL] Texture " + index + " is null/invalid.");
                return null;
            }

            Texture2D tex = texRes.ToTexture2D("tex_" + index, m_pointFilter, m_noMipmaps);
            if (tex == null)
            {
                if (!m_skipInvalidEntries)
                    Debug.Log("[FFL] Texture " + index + " could not be converted.");
                return null;
            }

            string path = m_outputFolder + "/Textures/tex_" + index + ".asset";
            AssetDatabase.CreateAsset(tex, AssetDatabase.GenerateUniqueAssetPath(path));
            return tex;
        }

        private Mesh ImportShape(VP_FFLiResource res, int index, bool createPrefab)
        {
            VP_FFLiResourceShape shape = res.GetShape(index);
            if (shape == null)
            {
                if (!m_skipInvalidEntries)
                    Debug.Log("[FFL] Shape " + index + " is null/invalid.");
                return null;
            }

            if (!shape.HasValidGeometry)
            {
                if (!m_skipInvalidEntries)
                    Debug.Log("[FFL] Skipping empty/invalid shape " + index);
                return null;
            }

            Mesh mesh = shape.ToUnityMesh("shape_" + index, GetMeshSettings());
            if (mesh == null || mesh.vertexCount == 0 || mesh.triangles == null || mesh.triangles.Length == 0)
            {
                if (!m_skipInvalidEntries)
                    Debug.Log("[FFL] Skipping shape " + index + " because Unity mesh is empty.");
                return null;
            }

            string meshPath = AssetDatabase.GenerateUniqueAssetPath(m_outputFolder + "/Meshes/shape_" + index + ".asset");
            AssetDatabase.CreateAsset(mesh, meshPath);

            if (createPrefab)
                CreatePrefabForMesh(mesh, index);

            return mesh;
        }

        private void CreatePrefabForMesh(Mesh mesh, int shapeIndex)
        {
            GameObject root = new GameObject("FFL_Shape_" + shapeIndex);
            GameObject bone = new GameObject("RootBone");
            bone.transform.parent = root.transform;
            bone.transform.localPosition = Vector3.zero;
            bone.transform.localRotation = Quaternion.identity;
            bone.transform.localScale = Vector3.one;

            SkinnedMeshRenderer smr = root.AddComponent<SkinnedMeshRenderer>();
            VP_FFLiRuntimeBuilder.ApplySingleBoneSkin(mesh, bone.transform);
            EditorUtility.SetDirty(mesh);

            smr.sharedMesh = mesh;
            smr.rootBone = bone.transform;
            smr.bones = new Transform[] { bone.transform };

            Material mat = new Material(m_shader != null ? m_shader : Shader.Find("Diffuse"));
            mat.name = "mat_shape_" + shapeIndex;

            string matPath = AssetDatabase.GenerateUniqueAssetPath(m_outputFolder + "/Materials/" + mat.name + ".mat");
            AssetDatabase.CreateAsset(mat, matPath);
            smr.sharedMaterial = mat;

            string prefabPath = AssetDatabase.GenerateUniqueAssetPath(m_outputFolder + "/Prefabs/FFL_Shape_" + shapeIndex + ".prefab");
            PrefabUtility.CreatePrefab(prefabPath, root);
            DestroyImmediate(root);
        }
    }
}
#endif
