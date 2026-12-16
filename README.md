# lav shaders

A custom 3D waving grass shader and plugin for Gorilla Tag, designed for the Unity 6 Built-In Render Pipeline.

## Features
- **3D Waving Grass**: Uses a geometry shader to extrude tapered grass blades directly from the ground mesh.
- **VR Optimized**: Supports Single-Pass Instanced VR rendering (`UNITY_VERTEX_INPUT_STEREO`) to ensure smooth performance.
- **Dynamic Wind**: Realistic sway based on time and world position.
- **Automatic Application**: The plugin automatically identifies and applies the grass material to terrain, floor, and pitground objects.

## Technical Details
- **Engine**: Unity 6 (Built-In Render Pipeline)
- **Framework**: BepInEx, 0Harmony
- **Shader**: Geometry Shader (HLSL)
- **Mod Type**: AssetBundle + C# Plugin

## Installation
1. Place the `lav_shader` AssetBundle in your `BepInEx/plugins` folder.
2. Place `lavShader.dll` in your `BepInEx/plugins` folder.
3. Launch Gorilla Tag. The mod will automatically initialize and apply the shader to the environment.

## Credits
- **Model**: gemma4:12b and Nex-N2-mini
- **Prompt Engineering**: Gemini 4 Hydrogen
- **Development**: Vladyslav

## Development Notes & Policy Compliance
This project was developed specifically to comply with the Gorilla Tag Fan Content Mod Policy. Many existing shaders were found to violate the rule regarding monetization; therefore, **lav shaders** is strictly non-monetized and follows all community guidelines.

For more information, please refer to the official policy: [https://www.gorillatagvr.com/fan-content-mod-policy](https://www.gorillatagvr.com/fan-content-mod-policy)

## License & Disclaimer
**Disclaimer:**
This product is not affiliated with Another Axiom Inc. or its videogames Gorilla Tag and Orion Drift and is not endorsed or otherwise sponsored by Another Axiom. Portions of the materials contained herein are property of Another Axiom. ©2021 Another Axiom Inc.

**License:**
This project is licensed under the GNU General Public License - Version 3 (GPLv3). This ensures that any modifications or derivative works based on this project remain open-source.
