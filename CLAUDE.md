# Project: lav shaders

## Environment
- Platform: Windows 11
- Engine: Unity 6 (Built-In Render Pipeline)
- Modding: BepInEx, 0Harmony

## Shader Rules (Unity 6 Built-In RP)
- **Do NOT overwrite** `EclipseGrass.shader` unless explicitly asked, as it is tuned for Unity 6 Built-In RP.
- **Avoid Hallucinated Constructs**: Do not use the following in Unity Built-In RP shaders:
    - `float4_unity_vp`
    - `TriangleStream<v2f> mut`
    - `mut.GetVertex()`
    - `#include "instancing.hlsl"` (use `UnityInstancing.cginc` instead)
    - `UNITY_VERTEX_INPUT_STEREO` in input structs (use `UNITY_VERTEX_INPUT_INSTANCE_ID`)
    - `UNITY_INITIALIZE_STEREO` (use `UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO` if required)
    - `UNITY_INITIALIZE_OUTPUT(o)` (must be `UNITY_INITIALIZE_OUTPUT(Type, o)`)
    - Multiplying world-space coordinates by `unity_ObjectToWorld` a second time inside the geometry stage.

## Assets
- **AssetBundle**: `lav_shader` (located in `Plugins/`)
- **Material**: `EclipseGrassMat` (inside `lav_shader`)
