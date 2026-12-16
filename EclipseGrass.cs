using System;
using System.Collections.Generic;
using UnityEngine;

namespace lavShaders
{
    public interface ILavShader
    {
        void Apply(Material grassMaterial, Dictionary<Material, Material> clonedMaterials, HashSet<string> loggedAffected);
    }

    public class EclipseGrass : ILavShader
    {
        private Dictionary<Material, Material> _clonedMaterials;
        private HashSet<string> _loggedAffected;
        private HashSet<Mesh> _processedGroundMeshes;

        public EclipseGrass(Dictionary<Material, Material> clonedMaterials, HashSet<string> loggedAffected)
        {
            _clonedMaterials = clonedMaterials;
            _loggedAffected = loggedAffected;

            _processedGroundMeshes = new HashSet<Mesh>();
        }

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
                   lower.Contains("candy") ||
                   lower.Contains("cane") ||
                   lower.Contains("ornament") ||
                   lower.Contains("present") ||
                   lower.Contains("icicle") ||
                   lower.Contains("branch") ||
                   lower.Contains("concrete");
        }

        private bool IsTargetGroundName(string name)
        {
            if (IsBanned(name)) return false;
            string lower = name.ToLower();
            return lower.Contains("pitground") ||
                   lower.Contains("grass") ||
                   lower.Contains("sand") ||
                   lower.Contains("bush") ||
                   lower.Contains("leaf") ||
                   lower.Contains("leaves") ||
                   lower.Contains("foliage");
        }

        private Material GetClonedGrassMaterial(Material orig, Material grassMaterial)
        {
            if (_clonedMaterials.TryGetValue(orig, out var cached))
                return cached;

            Material newMat = new Material(grassMaterial);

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
                UnityEngine.Debug.Log($"[AFFECTED] ({source}) Obj='{objName}' | Slot[{slotIndex}] Mat='{mat.name}' | AtlasSlice={slice}");
            }
        }

        private bool IsPlayerCollider(Collider collider)
        {
            if (collider == null || collider.isTrigger) return true;
            if (collider.transform.root == null) return false;

            string rootName = collider.transform.root.name.ToLower();
            if (rootName.Contains("gorilla")) return true;
            if (collider.gameObject.layer == LayerMask.NameToLayer("Gorilla Object")) return true;
            if (collider.gameObject.layer == LayerMask.NameToLayer("Player")) return true;

            return false;
        }

        private bool IsGroundCollider(Collider collider)
        {
            if (collider == null) return false;

            string name = collider.transform.root != null ? collider.transform.root.name.ToLower() : collider.gameObject.name.ToLower();
            if (name.Contains("terrain") || name.Contains("pitground") || name.Contains("pitgeo") || name.Contains("ground") || name.Contains("floor")) return true;

            Transform current = collider.transform;
            while (current != null)
            {
                string parentName = current.name.ToLower();
                if (parentName.Contains("terrain") || parentName.Contains("pitground") || parentName.Contains("pitgeo") || parentName.Contains("ground") || parentName.Contains("floor")) return true;
                current = current.parent;
            }

            return false;
        }

        private bool HasObstacleAbove(Vector3 worldPos)
        {
            return Physics.SphereCast(
                worldPos + Vector3.up * 0.05f,
                0.35f,
                Vector3.up,
                out RaycastHit hit,
                0.45f,
                ~0,
                QueryTriggerInteraction.Ignore
            ) && !IsPlayerCollider(hit.collider) && !IsGroundCollider(hit.collider);
        }

        private void ApplyVertexObstacleMask(MeshRenderer renderer)
        {
            MeshFilter filter = renderer.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null || !filter.sharedMesh.isReadable) return;
            if (_processedGroundMeshes.Contains(filter.sharedMesh)) return;

            Vector3[] vertices = filter.sharedMesh.vertices;
            Color[] colors = filter.sharedMesh.colors;
            bool hasColors = colors != null && colors.Length == vertices.Length;
            if (!hasColors)
            {
                colors = new Color[vertices.Length];
                for (int i = 0; i < vertices.Length; i++)
                {
                    colors[i] = Color.white;
                }
            }

            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 worldPos = filter.transform.TransformPoint(vertices[i]);
                colors[i].a = HasObstacleAbove(worldPos) ? 0f : 1f;
            }

            filter.sharedMesh.colors = colors;
            _processedGroundMeshes.Add(filter.sharedMesh);
        }

        public void Apply(Material grassMaterial, Dictionary<Material, Material> clonedMaterials, HashSet<string> loggedAffected)
        {
            _clonedMaterials = clonedMaterials;
            _loggedAffected = loggedAffected;

            Shader grassShader = grassMaterial.shader;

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
                            mats[i] = GetClonedGrassMaterial(mats[i], grassMaterial);
                            changed = true;
                        }
                    }
                    if (changed)
                    {
                        ApplyVertexObstacleMask(renderer);
                        renderer.sharedMaterials = mats;
                    }
                }
            }

            MeshRenderer[] allRenderers = GameObject.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);

            foreach (MeshRenderer renderer in allRenderers)
            {
                if (renderer.sharedMaterials == null || IsBanned(renderer.gameObject.name)) continue;

                Material[] mats = renderer.sharedMaterials;
                bool changed = false;

                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || mats[i].shader == grassShader) continue;
                    if (IsTargetGroundName(mats[i].name))
                    {
                        LogAffected("NamedMat", renderer.gameObject.name, mats[i], i);
                        mats[i] = GetClonedGrassMaterial(mats[i], grassMaterial);
                        changed = true;
                    }
                }

                if (changed)
                {
                    ApplyVertexObstacleMask(renderer);
                    renderer.sharedMaterials = mats;
                    continue;
                }

                string objLower = renderer.gameObject.name.ToLower();
                if (objLower.StartsWith("unitytempfile-"))
                {
                    Vector3 extents = renderer.bounds.extents;

                    bool isWideAndFlat = extents.x > 25f && extents.z > 25f && extents.y < 35f;

                    if (isWideAndFlat)
                    {
                        bool combinedChanged = false;
                        for (int i = 0; i < mats.Length; i++)
                        {
                            if (mats[i] == null || mats[i].shader == grassShader) continue;
                            if (IsBanned(mats[i].name)) continue;

                            int slice = mats[i].HasProperty("_BaseMap_AtlasSlice")
                                ? Mathf.RoundToInt(mats[i].GetFloat("_BaseMap_AtlasSlice"))
                                : -1;
                            int sliceSource = mats[i].HasProperty("_BaseMap_AtlasSliceSource")
                                ? Mathf.RoundToInt(mats[i].GetFloat("_BaseMap_AtlasSliceSource"))
                                : 0;
                            UnityEngine.Debug.Log($"[CombinedFloorSlot] Obj='{renderer.gameObject.name}' Slot[{i}] Mat='{mats[i].name}' Slice={slice}");
                            if (sliceSource != 1 && slice != 14 && slice != 17 && slice != 52) continue;

                            LogAffected("CombinedFloor", renderer.gameObject.name, mats[i], i);
                            mats[i] = GetClonedGrassMaterial(mats[i], grassMaterial);
                            combinedChanged = true;
                        }
                        if (combinedChanged)
                        {
                            ApplyVertexObstacleMask(renderer);
                            renderer.sharedMaterials = mats;
                        }
                    }
                }
            }
        }
    }
}
