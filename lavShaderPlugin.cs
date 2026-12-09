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
    private Dictionary<Material, Material> _clonedMaterials = new Dictionary<Material, Material>();
    private HashSet<string> _loggedAffected = new HashSet<string>();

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
        yield return new WaitForSeconds(4f);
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
                Logger.LogInfo($"Loaded bundle from {fullPath}.");
                ApplyGrassMaterial();
            }
        }
    }

    // Add any unwanted material or object names you see in the log right here:
    private bool IsBanned(string name)
    {
        string lower = name.ToLower();
        return lower.Contains("wood") ||
               lower.Contains("bark") ||
               lower.Contains("tree") ||
               lower.Contains("crate") ||
               lower.Contains("tv") ||
               lower.Contains("screen") ||
               lower.Contains("computer") ||
               lower.Contains("scoreboard") ||
               lower.Contains("wall") ||
               lower.Contains("collider") ||
               lower.Contains("rock") ||
               lower.Contains("stone") ||
               lower.Contains("cliff") ||
               lower.Contains("glass") ||
               lower.Contains("poster") ||
               lower.Contains("slide") ||
               lower.Contains("metal") ||
               lower.Contains("fur") ||
               lower.Contains("glider") ||
               lower.Contains("ninja") ||
               lower.Contains("snowball") ||
               lower.Contains("snowman") ||
               lower.Contains("gift") ||
               lower.Contains("concrete");
    }

    private bool IsTargetGroundName(string name)
    {
        if (IsBanned(name)) return false;
        string lower = name.ToLower();
        return lower.Contains("pitground") ||
               lower.Contains("grass") ||
               lower.Contains("snow") ||
               lower.Contains("sand") ||
               lower.Contains("bush") ||
               lower.Contains("leaf") ||
               lower.Contains("leaves") ||
               lower.Contains("foliage");
    }

    private Material GetClonedGrassMaterial(Material orig)
    {
        if (_clonedMaterials.TryGetValue(orig, out var cached))
            return cached;

        Material newMat = new Material(_grassMaterial);

        if (orig.HasProperty("_BaseMap_Atlas"))
        {
            Texture atlas = orig.GetTexture("_BaseMap_Atlas");
            if (atlas != null)
            {
                if (newMat.HasProperty("_BaseMap_Atlas")) newMat.SetTexture("_BaseMap_Atlas", atlas);
                if (newMat.HasProperty("_UseAtlas")) newMat.SetFloat("_UseAtlas", 1f);
                if (orig.HasProperty("_BaseMap_AtlasSlice") && newMat.HasProperty("_BaseMap_AtlasSlice"))
                    newMat.SetFloat("_BaseMap_AtlasSlice", orig.GetFloat("_BaseMap_AtlasSlice"));
                if (orig.HasProperty("_BaseMap_AtlasSliceSource") && newMat.HasProperty("_BaseMap_AtlasSliceSource"))
                    newMat.SetFloat("_BaseMap_AtlasSliceSource", orig.GetFloat("_BaseMap_AtlasSliceSource"));
            }
        }
        else if (orig.HasProperty("_BaseMap") || orig.HasProperty("_MainTex"))
        {
            Texture tex = orig.HasProperty("_BaseMap") ? orig.GetTexture("_BaseMap") : orig.GetTexture("_MainTex");
            if (tex != null)
            {
                if (newMat.HasProperty("_BaseMap")) newMat.SetTexture("_BaseMap", tex);
                if (newMat.HasProperty("_UseAtlas")) newMat.SetFloat("_UseAtlas", 0f);
            }
        }

        if (orig.HasProperty("_BaseColor") || orig.HasProperty("_Color"))
        {
            Color c = orig.HasProperty("_BaseColor") ? orig.GetColor("_BaseColor") : orig.GetColor("_Color");
            if (newMat.HasProperty("_BaseColor")) newMat.SetColor("_BaseColor", c);
            if (newMat.HasProperty("_Color")) newMat.SetColor("_Color", c);
        }

        _clonedMaterials[orig] = newMat;
        return newMat;
    }

    private void LogAffected(string source, string objName, Material mat, int slotIndex)
    {
        float slice = mat.HasProperty("_BaseMap_AtlasSlice") ? mat.GetFloat("_BaseMap_AtlasSlice") : -1f;
        string key = $"{source}|{objName}|{mat.name}|{slotIndex}|{slice}";
        if (_loggedAffected.Add(key))
        {
            Logger.LogInfo($"[AFFECTED] ({source}) Obj='{objName}' | Slot[{slotIndex}] Mat='{mat.name}' | AtlasSlice={slice}");
        }
    }

    private void ApplyGrassMaterial()
    {
        if (_grassMaterial == null) return;

        Shader grassShader = _grassMaterial.shader;

        // 1. Target pitgeo hierarchy (including inactive children)
        GameObject pitGeo = GameObject.Find("Environment Objects/LocalObjects_Prefab/Forest/Terrain/pitgeo");
        if (pitGeo != null)
        {
            foreach (MeshRenderer renderer in pitGeo.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.sharedMaterials == null || IsBanned(renderer.gameObject.name)) continue;

                Material[] mats = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || mats[i].shader == grassShader) continue;
                    if (IsTargetGroundName(mats[i].name))
                    {
                        LogAffected("pitgeo", renderer.gameObject.name, mats[i], i);
                        mats[i] = GetClonedGrassMaterial(mats[i]);
                        changed = true;
                    }
                }
                if (changed) renderer.sharedMaterials = mats;
            }
        }

        // 2. Scan all active renderers: named ground/foliage materials + Forest combined floor mesh
        MeshRenderer[] allRenderers = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);

        foreach (MeshRenderer renderer in allRenderers)
        {
            if (renderer.sharedMaterials == null || IsBanned(renderer.gameObject.name)) continue;

            Material[] mats = renderer.sharedMaterials;
            bool changed = false;

            // Check A: Named ground/grass/snow/sand/bush materials
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null || mats[i].shader == grassShader) continue;
                if (IsTargetGroundName(mats[i].name))
                {
                    LogAffected("NamedMat", renderer.gameObject.name, mats[i], i);
                    mats[i] = GetClonedGrassMaterial(mats[i]);
                    changed = true;
                }
            }

            if (changed)
            {
                renderer.sharedMaterials = mats;
                continue;
            }

             // Check B: Combined Forest floor mesh (UnityTempFile- + bounds/position + AtlasSlice check)
            string objLower = renderer.gameObject.name.ToLower();
            if (objLower.StartsWith("unitytempfile-"))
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
                        if (mats[i] == null || mats[i].shader == grassShader) continue;
                        if (IsBanned(mats[i].name)) continue;

                        // Only allow Forest ground slices (17 & 52) and skip Stump/prop slice (2)
                        int slice = mats[i].HasProperty("_BaseMap_AtlasSlice")
                            ? Mathf.RoundToInt(mats[i].GetFloat("_BaseMap_AtlasSlice"))
                            : -1;
                        if (slice != 17 && slice != 52) continue;

                        LogAffected("CombinedFloor", renderer.gameObject.name, mats[i], i);
                        mats[i] = GetClonedGrassMaterial(mats[i]);
                        combinedChanged = true;
                    }
                    if (combinedChanged)
                    {
                        renderer.sharedMaterials = mats;
                    }
                }
            }
        }
    }
}