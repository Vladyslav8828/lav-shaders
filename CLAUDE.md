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
- Current version in the mod is `0.3.0` (`BepInPlugin` version in `lavShaderPlugin.cs`).
- `EclipseGrass.cs` currently replaces the old heightmap obstacle system with a per-vertex `Color.a` mask:
  - `BakeHeightmap`, `_obstacleTex`, `_ObstacleHeightMap`, `_ObstacleMapBounds`, and `_UseObstacleMap` are no longer used.
  - Converted ground renderers get `mesh.colors` updated once per readable shared `Mesh`, tracked with `_processedGroundMeshes`.
  - `ApplyVertexObstacleMask(renderer)` is called after `pitgeo` material changes and after successful `CombinedFloor` material changes.
  - The mask uses upward `SphereCast`s from each vertex and treats non-player, non-ground blockers as overhead obstacles (`a = 0`); otherwise it defaults to `a = 1`.
- `EclipseGrass.shader` is URP-tuned and avoids the non-URP constructs listed above.
- Current blade-slope cutoff is `faceNormal.y < 0.75`, so only flat/gently-sloped ground spawns blades.
- Combined floor logic targets atlas slices `14` (Winter), `17` (Summer), and `52` (Fall), with `_BaseMap_AtlasSliceSource == 1` also allowed.
- Root-to-tip shading uses `input.bladeT` in `frag` with `lerp(_RootDarkness, _TipBrightness, pow(saturate(input.bladeT), 0.75))`; `bladeT` is `0.0` on ground/root vertices and `1.0` on tips.
- Non-solid Christmas decor and angled props should be skipped via mesh bounds/slice checks, shader alpha-sum sub-triangle filtering, and blocked collider range tests.
- Slide/bridge/ramp-like blockers are packed into `_BlockedCenters`, `_BlockedExtents`, and `_BlockedCount` on the CPU and checked in `geom` to skip blade emission poke-throughs.
- Last verified build succeeded with `0 Warning(s)` and `0 Error(s)`.
