using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using BepInEx;
using lavShaders;

namespace lavShaders
{
    [BepInPlugin("com.vladyslav.gtag.lavshader", "lav shader", "0.2.0")]
    public class LavShaderPlugin : BaseUnityPlugin
    {
        private Material _grassMaterial;
        private Dictionary<Material, Material> _clonedMaterials = new Dictionary<Material, Material>();
        private HashSet<string> _loggedAffected = new HashSet<string>();
        private List<ILavShader> _shaders = new List<ILavShader>();

        void Awake()
        {
            Logger.LogInfo("lav shader Initialized");

            // Initialize shaders
            _shaders.Add(new EclipseGrass(_clonedMaterials, _loggedAffected));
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
                ApplyShaders();
                yield return new WaitForSeconds(5f);
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single || mode == LoadSceneMode.Additive)
            {
                ApplyShaders();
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
                    ApplyShaders();
                }
            }
        }

        private void ApplyShaders()
        {
            if (_grassMaterial == null) return;

            foreach (var shader in _shaders)
            {
                shader.Apply(_grassMaterial, _clonedMaterials, _loggedAffected);
            }
        }
    }
}
