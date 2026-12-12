# Project: lav shaders

## Overview
A mod for Gorilla Tag that implements a custom grass shader (`EclipseGrass`). It uses a custom AssetBundle to provide the grass material and handles runtime application of the shader to the environment.

## Environment
- **Platform**: Windows 11
- **Engine**: Unity 6 (Universal Render Pipeline - URP)
- **Modding Framework**: BepInEx, 0Harmony
- **Target Framework**: .NET Standard 2.1

## Shader Rules (URP)
- **Do NOT overwrite** `EclipseGrass.shader` unless explicitly asked, as it is tuned for URP.
- **Avoid Hallucinated Constructs**: Do not use the following in URP shaders:
    - `float4_unity_vp` (use `GetVertexPosition()` or similar URP standard)
    - `TriangleStream<v2f> mut`
    - `mut.GetVertex()`
    - `#include "instancing.hlsl"` (use `UnityInstancing.cginc` instead)
    - `UNITY_VERTEX_INPUT_STEREO` in input structs (use `UNITY_VERTEX_INPUT_INSTANCE_ID`)
    - `UNITY_INITIALIZE_STEREO` (use `UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO` if required)
    - `UNITY_INITIALIZE_OUTPUT(o)` (must be `UNITY_INITIALIZE_OUTPUT(Type, o)`)
    - Multiplying world-space coordinates by `unity_ObjectToWorld` a second time inside the geometry stage.

## Assets & Files
- **AssetBundle**: `lav_shader` (located in the plugin directory)
- **Material**: `EclipseGrassMat` (inside the `lav_shader` bundle)
- **Main Plugin Entry**: `lavShaderPlugin.cs`
- **Shader File**: `EclipseGrass.shader`
- **Project File**: `lavShader.csproj`

## Development Notes
- The mod uses a repeating loop to ensure shaders are applied even as the environment changes or scene loads.
- The AssetBundle handles the grass material and its associated textures.
- `EclipseGrass.cs` is a new component related to the grass logic.
