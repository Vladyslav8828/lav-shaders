# lav shaders

A custom 3D waving grass shader and plugin for Gorilla Tag, designed for the Unity 6 Built-In Render Pipeline.

## Features
- **3D Waving Grass**: Uses a geometry shader to extrude and animate tapered grass blades directly from the ground mesh.
- **VR Optimized**: Supports Single-Pass Instanced VR rendering (`UNITY_VERTEX_INPUT_STEREO`).
- **Dynamic Wind**: Realistic sway based on time and world position.
- **Automatic Application**: The plugin automatically identifies and applies the grass material to terrain, floor, and pitground objects.

## Technical Details
- **Engine**: Unity 6 (Built-In Render Pipeline)
- **Framework**: BepInEx, 0Harmony
- **Shader**: Geometry Shader (HLSL)
- **Mod Type**: AssetBundle + C# Plugin

## Installation
1. Place the `lav_shader` AssetBundle in your `BepInEx/plugins` folder.
2. Place `GrassMod.dll` in your `BepInEx/plugins` folder.
3. Launch Gorilla Tag. The mod will automatically initialize and apply the shader to the environment.

## Credits
- **Model**: gemma4:12b
- **Prompt Engineering**: Gemini 4 Hydrogen
- **Development**: Created by Vladyslav

## License
This project is licensed under the GNU General Public License - Version 3 (GPLv3). This ensures that any modifications or derivative works based on this project remain open-source.
