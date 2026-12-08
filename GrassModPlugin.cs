using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using BepInEx;

[BepInPlugin("com.user.gtag.grassmod", "Grass Mod", "1.0.0")]
public class GrassModPlugin : BaseUnityPlugin
{
    private Material _grassMaterial;
    private HashSet<string> _loggedPitGeoMaterials = new HashSet<string>();

    void Awake()
    {
        Logger.LogInfo("Grass Mod Initialized");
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

        // Fallback to .unity3d if file not found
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

    private void ApplyGrassMaterial()
    {
        if (_grassMaterial == null) return;

        // Branch 1: Target the specific pitgeo hierarchy
        GameObject pitGeo = GameObject.Find("Environment Objects/LocalObjects_Prefab/Forest/Terrain/pitgeo");
        if (pitGeo != null)
        {
            MeshRenderer[] children = pitGeo.GetComponentsInChildren<MeshRenderer>(true);
            foreach (MeshRenderer renderer in children)
            {
                if (renderer.sharedMaterials == null) continue;

                // Skip walls or colliders
                string name = renderer.gameObject.name.ToLower();
                if (name.Contains("wall") || name.Contains("collider")) continue;

                // Skip if already using our material
                bool alreadyApplied = false;
                foreach (var mat in renderer.sharedMaterials)
                {
                    if (mat == _grassMaterial)
                    {
                        alreadyApplied = true;
                        break;
                    }
                }
                if (alreadyApplied) continue;

                Material[] mats = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != null && mats[i].name.IndexOf("pitground", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        if (!_loggedPitGeoMaterials.Contains(mats[i].name))
                        {
                            Logger.LogInfo($"Found unique pitgeo material: {mats[i].name}");
                            _loggedPitGeoMaterials.Add(mats[i].name);
                        }

                        mats[i] = _grassMaterial;
                        changed = true;
                    }
                }

                if (changed)
                {
                    renderer.sharedMaterials = mats;
                }
            }
        }

        // Branch 2: General scan for statically batched or other meshes + UnityTempFile logic
        MeshRenderer[] allRenderers = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        int updatedCount = 0;

        foreach (MeshRenderer renderer in allRenderers)
        {
            if (renderer.sharedMaterials == null) continue;

            // Skip if already using our material
            bool alreadyApplied = false;
            foreach (var mat in renderer.sharedMaterials)
            {
                if (mat == _grassMaterial)
                {
                    alreadyApplied = true;
                    break;
                }
            }
            if (alreadyApplied) continue;

            bool shouldUpdate = false;

            // Logic A: pitground check
            Material[] mats = renderer.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] != null && mats[i].name.IndexOf("pitground", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    mats[i] = _grassMaterial;
                    changed = true;
                }
            }
            if (changed)
            {
                renderer.sharedMaterials = mats;
                updatedCount++;
                continue;
            }

            // Logic B: UnityTempFile- combined check
            string name = renderer.gameObject.name.ToLower();
            if (name.StartsWith("unitytempfile-") && name.Contains("combined"))
            {
                Vector3 pos = renderer.transform.position;
                Vector3 extents = renderer.bounds.extents;

                // Check dimensions: wide and flat
                bool isWideAndFlat = extents.x > 20f && extents.z > 20f && extents.y < 10f;

                // Check position: centered near (-54.78f, 1.67f, -59.79f) within 10 units
                float dist = Vector3.Distance(pos, new Vector3(-54.78f, 1.67f, -59.79f));

                if (isWideAndFlat && dist < 10f)
                {
                    // Since we checked 'changed' above, we know 'mats' doesn't have pitground.
                    // But if any slot in sharedMaterials is not null, we can just replace all non-nulls
                    // or specifically the ones that were "combined" meshes.
                    // To be safe, we replace all slots in this specific renderer.
                    for (int i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] != null) mats[i] = _grassMaterial;
                    }
                    renderer.sharedMaterials = mats;
                    updatedCount++;
                }
            }
        }

        if (updatedCount > 0)
        {
            Logger.LogInfo($"Applied grass material to {updatedCount} additional renderers.");
        }
    }
}
