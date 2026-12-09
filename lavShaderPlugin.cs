using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using BepInEx;

[BepInPlugin("com.vladyslav.gtag.lavshader", "lav shader", "0.1.0")]
public class LavShaderPlugin : BaseUnityPlugin
{
    private Material _grassMaterial;
    private HashSet<string> _loggedPitGeoMaterials = new HashSet<string>();
    private Dictionary<Material, Material> _clonedMaterials = new Dictionary<Material, Material>();

    void Awake()
    {
        Logger.LogInfo("lav shader Initialized");
    }

    void Start()
    {
        LoadAndApplyBundle();
        SceneManager.sceneLoaded += OnSceneLoaded;
        StartCoroutine(RepeatingApplyLoop());
    }

    void OnApplicationQuit()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private IEnumerator RepeatingApplyLoop()
    {
        yield return new WaitForSeconds(5f);
        while (true)
        {
            ApplyGrassMaterial();
            yield return new WaitForSeconds(5f);
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single || mode == LoadSceneMode.Additive)
        {
            ApplyGrassMaterial();
        }
    }

    private void LoadAndApplyBundle()
    {
        string bundleName = "lav_shader";
        string fullPath = System.IO.Path.Combine(Paths.PluginPath, bundleName);

        AssetBundle bundle = AssetBundle.LoadFromFile(fullPath);

        if (bundle == null)
        {
            string fallbackPath = System.IO.Path.Combine(Paths.PluginPath, bundleName + ".unity3d");
            bundle = AssetBundle.LoadFromFile(fallbackPath);
            if (bundle != null) fullPath = fallbackPath;
        }

        if (bundle != null)
        {
            _grassMaterial = bundle.LoadAsset<Material>("EclipseGrassMat");
            if (_grassMaterial != null)
            {
                Logger.LogInfo($"Successfully loaded bundle from {fullPath} and material 'EclipseGrassMat'.");
                ApplyGrassMaterial();
            }
            else
            {
                Logger.LogError($"Bundle loaded from {fullPath} but material 'EclipseGrassMat' was missing.");
            }
        }
        else
        {
            Logger.LogError($"Failed to load bundle from {fullPath} or fallback.");
        }
    }

    private Texture FindColorTexture(Material orig)
    {
        if (orig.HasProperty("_BaseMap_Atlas"))
        {
            Texture atlas = orig.GetTexture("_BaseMap_Atlas");
            if (atlas != null) return atlas;
        }

        foreach (string propName in orig.GetTexturePropertyNames())
        {
            string lowerProp = propName.ToLower();
            if (lowerProp.Contains("bump") || lowerProp.Contains("normal") || lowerProp.Contains("lightmap") || lowerProp.Contains("mask"))
                continue;

            Texture t = orig.GetTexture(propName);
            if (t != null) return t;
        }

        return null;
    }

    private Material GetClonedGrassMaterial(Material orig)
    {
        if (_clonedMaterials.TryGetValue(orig, out var cached))
        {
            return cached;
        }

        Material newMat = new Material(_grassMaterial);
        Texture foundTex = FindColorTexture(orig);

        if (foundTex != null)
        {
            if (foundTex is Texture2DArray)
            {
                if (newMat.HasProperty("_BaseMap_Atlas")) newMat.SetTexture("_BaseMap_Atlas", foundTex);
                if (newMat.HasProperty("_UseAtlas")) newMat.SetFloat("_UseAtlas", 1f);

                if (orig.HasProperty("_BaseMap_AtlasSlice") && newMat.HasProperty("_BaseMap_AtlasSlice"))
                {
                    newMat.SetFloat("_BaseMap_AtlasSlice", orig.GetFloat("_BaseMap_AtlasSlice"));
                }
                if (orig.HasProperty("_BaseMap_AtlasSliceSource") && newMat.HasProperty("_BaseMap_AtlasSliceSource"))
                {
                    newMat.SetFloat("_BaseMap_AtlasSliceSource", orig.GetFloat("_BaseMap_AtlasSliceSource"));
                }
            }
            else
            {
                if (newMat.HasProperty("_BaseMap")) newMat.SetTexture("_BaseMap", foundTex);
                if (newMat.HasProperty("_UseAtlas")) newMat.SetFloat("_UseAtlas", 0f);
            }
        }

        if (orig.HasProperty("_BaseColor") || orig.HasProperty("_Color"))
        {
            Color c = orig.HasProperty("_BaseColor")
                ? orig.GetColor("_BaseColor")
                : orig.GetColor("_Color");

            if (newMat.HasProperty("_BaseColor")) newMat.SetColor("_BaseColor", c);
            if (newMat.HasProperty("_Color")) newMat.SetColor("_Color", c);
        }

        _clonedMaterials.Add(orig, newMat);
        return newMat;
    }

    private bool IsTargetGroundMaterial(string matName)
    {
        string lower = matName.ToLower();
        if (lower.Contains("glass") || lower.Contains("wood") || lower.Contains("bark") || lower.Contains("tree")) return false;
        return lower.Contains("pitground") ||
               lower.Contains("snow") ||
               lower.Contains("sand") ||
               lower.Contains("grass") ||
               lower.Contains("bush") ||
               lower.Contains("leaf") ||
               lower.Contains("leaves") ||
               lower.Contains("foliage");
    }

    private bool IsAlreadyConverted(Material[] mats, Shader grassShader)
    {
        foreach (var mat in mats)
        {
            if (mat == _grassMaterial || (mat != null && mat.shader == grassShader))
            {
                return true;
            }
        }
        return false;
    }

    private void ApplyGrassMaterial()
    {
        if (_grassMaterial == null) return;

        Shader grassShader = _grassMaterial.shader;

        // Branch 1: Target the specific pitgeo hierarchy
        GameObject pitGeo = GameObject.Find("Environment Objects/LocalObjects_Prefab/Forest/Terrain/pitgeo");
        if (pitGeo != null)
        {
            MeshRenderer[] children = pitGeo.GetComponentsInChildren<MeshRenderer>(true);
            foreach (MeshRenderer renderer in children)
            {
                if (renderer.sharedMaterials == null) continue;

                string name = renderer.gameObject.name.ToLower();
                if (name.Contains("wall") || name.Contains("collider")) continue;
                if (IsAlreadyConverted(renderer.sharedMaterials, grassShader)) continue;

                Material[] mats = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != null && IsTargetGroundMaterial(mats[i].name))
                    {
                        if (!_loggedPitGeoMaterials.Contains(mats[i].name))
                        {
                            Logger.LogInfo($"Found unique pitgeo material: {mats[i].name}");
                            _loggedPitGeoMaterials.Add(mats[i].name);
                        }

                        mats[i] = GetClonedGrassMaterial(mats[i]);
                        changed = true;
                    }
                }

                if (changed)
                {
                    renderer.sharedMaterials = mats;
                }
            }
        }

        // Branch 2: General scan for statically batched or other meshes + UnityTempFile combined floor
        MeshRenderer[] allRenderers = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        int updatedCount = 0;

        foreach (MeshRenderer renderer in allRenderers)
        {
            if (renderer.sharedMaterials == null) continue;
            if (IsAlreadyConverted(renderer.sharedMaterials, grassShader)) continue;

            Material[] mats = renderer.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] != null && IsTargetGroundMaterial(mats[i].name))
                {
                    mats[i] = GetClonedGrassMaterial(mats[i]);
                    changed = true;
                }
            }

            if (changed)
            {
                renderer.sharedMaterials = mats;
                updatedCount++;
                continue;
            }

            // Logic B: UnityTempFile- combined floor check (sub-materials are also named UnityTempFile-*)
            string name = renderer.gameObject.name.ToLower();
            if (name.StartsWith("unitytempfile-"))
            {
                Vector3 pos = renderer.bounds.center;
                Vector3 extents = renderer.bounds.extents;

                bool isWideAndFlat = extents.x > 20f && extents.z > 20f && extents.y < 10f;
                float dist = Vector3.Distance(pos, new Vector3(-54.78f, 1.67f, -59.79f));

                if (isWideAndFlat && dist < 10f)
                {
                    bool combinedChanged = false;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] == null) continue;
                        Texture t = FindColorTexture(mats[i]);
                        // Skip non-atlas/UI/screen textures if a non-atlas texture is attached
                        if (t != null && !(t is Texture2DArray))
                        {
                            string tName = t.name.ToLower();
                            if (tName.Contains("screen") || tName.Contains("tv") || tName.Contains("ui") || tName.Contains("font"))
                                continue;
                        }

                        mats[i] = GetClonedGrassMaterial(mats[i]);
                        combinedChanged = true;
                    }
                    if (combinedChanged)
                    {
                        renderer.sharedMaterials = mats;
                        updatedCount++;
                        Logger.LogInfo($"Applied grass to combined floor: {renderer.gameObject.name}");
                    }
                }
            }
        }

        if (updatedCount > 0)
        {
            Logger.LogInfo($"Applied grass material to {updatedCount} additional renderers.");
        }
    }
}