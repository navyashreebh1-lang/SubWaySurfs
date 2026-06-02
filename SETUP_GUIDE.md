# Subway Surfers Clone — Unity 6 Complete Setup Guide

## Table of Contents
1. Project Setup
2. Folder Structure
3. Scene Hierarchy
4. Prefab Setup Guide
5. Script Assignment Reference
6. Android Build Settings
7. Performance Optimization Tips

---

## 1. PROJECT SETUP

### Unity Version
- **Required:** Unity 6 (6000.0.x LTS)
- **Render Pipeline:** Universal Render Pipeline (URP)
- **Template:** 3D (URP)

### Required Packages (Window > Package Manager)
| Package | Version | Purpose |
|---|---|---|
| TextMeshPro | Latest | UI text rendering |
| Input System | Latest | Enhanced touch/swipe input |
| Universal RP | Latest | Mobile-optimized rendering |
| Cinemachine | Latest | (Optional) advanced camera rigs |

### Project Settings
```
Edit > Project Settings > Player:
  Company Name: YourStudio
  Product Name: CityRunner
  Bundle Identifier: com.yourstudio.cityrunner

Edit > Project Settings > Quality:
  Active Quality Level: Medium (for Android)
  Anti Aliasing: 2x MSAA
  Soft Particles: OFF
  Realtime Reflection Probes: OFF

Edit > Project Settings > Physics:
  Gravity: (0, -25, 0)   ← matches PlayerController gravity setting
  Layer Collision Matrix: (see Layer Setup below)
```

---

## 2. FOLDER STRUCTURE

```
Assets/
├── Scenes/
│   └── Main.unity                ← single scene for entire game
├── Scripts/
│   ├── Player/
│   │   ├── PlayerController.cs
│   │   └── CameraFollow.cs
│   ├── Managers/
│   │   ├── GameManager.cs
│   │   └── UIManager.cs
│   ├── Environment/
│   │   └── InfiniteLevelGenerator.cs
│   ├── Obstacles/
│   │   └── ObstacleSpawner.cs
│   ├── Collectibles/
│   │   ├── CoinManager.cs
│   │   └── PowerUpManager.cs
│   ├── Audio/
│   │   └── AudioManager.cs
│   └── Utils/
│       └── ObjectPool.cs
├── Prefabs/
│   ├── Player/
│   │   └── Player.prefab
│   ├── Environment/
│   │   ├── RoadSection.prefab
│   │   ├── BuildingA.prefab
│   │   ├── BuildingB.prefab
│   │   ├── BuildingC.prefab
│   │   ├── StreetLight.prefab
│   │   ├── Tree.prefab
│   │   └── Sign.prefab
│   ├── Obstacles/
│   │   ├── Train.prefab
│   │   ├── Barricade.prefab
│   │   ├── Roadblock.prefab
│   │   └── MovingObstacle.prefab
│   └── Collectibles/
│       ├── Coin.prefab
│       ├── MagnetPowerUp.prefab
│       ├── SpeedBoostPowerUp.prefab
│       └── DoubleScorePowerUp.prefab
├── Materials/
│   ├── Road_Mat.mat
│   ├── Building_Mat.mat
│   └── Coin_Mat.mat (gold metallic)
├── Audio/
│   ├── Music/
│   │   └── background_loop.mp3
│   └── SFX/
│       ├── coin_collect.wav
│       ├── jump.wav
│       ├── collision.wav
│       ├── powerup.wav
│       └── button_click.wav
├── Textures/
│   ├── road_diffuse.png
│   ├── building_atlas.png
│   └── ui_atlas.png
└── Animations/
    ├── Player/
    │   ├── Run.anim
    │   ├── Jump.anim
    │   ├── Slide.anim
    │   ├── Death.anim
    │   ├── Left.anim
    │   └── Right.anim
    └── Player.controller
```

---

## 3. SCENE HIERARCHY

```
Main [Scene]
│
├── ──────── MANAGERS ────────
│   └── [GameManagers] (Empty GameObject)
│       ├── GameManager.cs
│       ├── UIManager.cs
│       ├── AudioManager.cs
│       ├── ObjectPool.cs
│       ├── PowerUpManager.cs
│       └── CoinManager.cs
│
├── ──────── ENVIRONMENT ────────
│   └── [LevelGenerator] (Empty GameObject)
│       └── InfiniteLevelGenerator.cs
│       └── ObstacleSpawner.cs
│
├── ──────── PLAYER ────────
│   └── Player (Prefab Instance)
│       ├── PlayerController.cs         ← on root
│       ├── CharacterController         ← on root
│       ├── Animator                    ← on root
│       ├── PlayerMesh (child)          ← visible character model
│       │   └── Skinned Mesh Renderer
│       └── CoinCollectTrigger (child)  ← Capsule Collider, Is Trigger
│
├── ──────── CAMERA ────────
│   └── Main Camera
│       ├── Camera component
│       ├── CameraFollow.cs
│       └── AudioListener
│
├── ──────── LIGHTING ────────
│   ├── Directional Light
│   │   └── (Main sun light, soft shadows)
│   └── Global Volume
│       └── (URP Post-processing: Bloom, Color Grading, Vignette)
│
└── ──────── UI ────────
    └── UICanvas (Screen Space - Overlay)
        ├── MainMenuPanel
        │   ├── Background Image
        │   ├── GameTitle_Text (TMP)
        │   ├── HighScore_Text (TMP)
        │   └── PlayButton
        ├── HUDPanel
        │   ├── Score_Text (TMP)     ← top-left
        │   ├── Coins_Text (TMP)     ← top-right
        │   ├── HighScore_Text (TMP) ← top-center
        │   ├── PauseButton
        │   └── PowerUpIndicator
        │       ├── PowerUpName_Text (TMP)
        │       └── ProgressBar (Image, Fill Method: Horizontal)
        ├── PauseMenuPanel
        │   ├── ResumeButton
        │   ├── RestartButton
        │   ├── MainMenuButton
        │   ├── MusicToggle
        │   └── SFXToggle
        └── GameOverPanel
            ├── Score_Text (TMP)
            ├── Coins_Text (TMP)
            ├── HighScore_Text (TMP)
            ├── NewHighScore_Text (TMP)  ← hidden by default
            ├── RestartButton
            └── MainMenuButton
```

---

## 4. PREFAB SETUP GUIDE

### Player.prefab
```
Root GameObject "Player"
  - Tag: Player
  - Layer: Player
  Components:
    ✅ CharacterController
       Center: (0, 1, 0)
       Height: 2.0
       Radius: 0.4
    ✅ PlayerController.cs
    ✅ Animator
       Controller: Player.controller (see Animation section)

Child "CoinCollectTrigger"
  - Capsule Collider (Is Trigger = true)
  - Center: (0, 0.5, 0), Height: 2.0, Radius: 0.5
  → Coins use OnTriggerEnter so this sphere collects them
```

### RoadSection.prefab
```
Root "RoadSection"
  - Static: OFF (moved by pooling)
  Mesh: Wide road tile, 30 units long, 7.5 units wide
  Material: Road_Mat (URP/Lit)
  BoxCollider: matches mesh, Layer: Ground
  No scripts required (managed by InfiniteLevelGenerator)
```

### Obstacle Prefabs (Train, Barricade, Roadblock)
```
Root "Train" (example)
  - Tag: Obstacle
  - Layer: Obstacle
  Mesh: Train/barrier geometry
  BoxCollider: fitted to mesh
  Material: appropriate material
  AutoReturnToPool.cs  ← added at runtime by ObstacleSpawner
```

### MovingObstacle.prefab
```
Root "MovingObstacle"
  - Tag: Obstacle
  - Layer: Obstacle
  Mesh: distinctive moving obstacle
  BoxCollider
  MovingObstacle.cs  ← handles lateral movement
  AutoReturnToPool.cs ← added at runtime
```

### Coin.prefab
```
Root "Coin"
  - Tag: Collectible
  - Layer: Collectible
  Mesh: low-poly coin disc (8-16 verts)
  Material: Coin_Mat (Metallic=1, Smoothness=0.8, Gold color)
  SphereCollider (Is Trigger = true, Radius: 0.4)
  Collectible.cs ← initialized at runtime by CoinManager
```

### Power-Up Prefabs (Magnet, SpeedBoost, DoubleScore)
```
Root "MagnetPowerUp"
  - Tag: Collectible
  Mesh: distinct shape per power-up type
  SphereCollider (Is Trigger = true)
  Particle System (glow aura, looping)
  Collectible.cs ← initialized at runtime by PowerUpManager
```

---

## 5. OBJECTPOOL CONFIGURATION

On the [GameManagers] GameObject, configure ObjectPool Inspector entries:

| Key | Prefab | Initial Size |
|---|---|---|
| Road | RoadSection | 10 |
| BuildingA | BuildingA | 8 |
| BuildingB | BuildingB | 8 |
| BuildingC | BuildingC | 8 |
| StreetLight | StreetLight | 16 |
| Tree | Tree | 8 |
| Sign | Sign | 4 |
| Train | Train | 8 |
| Barricade | Barricade | 10 |
| Roadblock | Roadblock | 10 |
| MovingObstacle | MovingObstacle | 6 |
| Coin | Coin | 60 |
| MagnetPowerUp | MagnetPowerUp | 3 |
| SpeedBoostPowerUp | SpeedBoostPowerUp | 3 |
| DoubleScorePowerUp | DoubleScorePowerUp | 3 |

---

## 6. ANIMATION SETUP

### Animator Controller (Player.controller)
States:
```
[Any State] ──(Die trigger)──→ Death (Exit Time = 1.0)

Idle ──(Run bool=true)──→ Running
Running ──(Jump trigger)──→ Jump ──(exit time 0.9)──→ Running
Running ──(Slide bool=true)──→ Slide ──(Slide bool=false)──→ Running
Running ──(Left trigger)──→ SwipeLeft ──(exit time 0.3)──→ Running
Running ──(Right trigger)──→ SwipeRight ──(exit time 0.3)──→ Running
```
Parameters:
- `Run` (Bool)
- `Jump` (Trigger)
- `Slide` (Bool)
- `Die` (Trigger)
- `Left` (Trigger)
- `Right` (Trigger)

---

## 7. LAYER SETUP

```
Layer 0: Default
Layer 6: Ground     → Player collides, Obstacles don't
Layer 7: Player     → used for character
Layer 8: Obstacle   → tagged "Obstacle", triggers death
Layer 9: Collectible → tagged "Collectible", triggers collection

Physics Matrix:
           Default  Ground  Player  Obstacle  Collectible
Default       ✅      ✅      ✅       ✅          ✅
Ground        ✅      ❌      ✅       ✅          ❌
Player        ✅      ✅      ❌       ✅          ✅
Obstacle      ✅      ✅      ✅       ❌          ❌
Collectible   ✅      ❌      ✅       ❌          ❌
```

---

## 8. ANDROID BUILD SETTINGS

### Build Settings (File > Build Settings)
```
Platform: Android
  Texture Compression: ASTC
  Export Project: OFF
  Run Device: [your device]
```

### Player Settings (Android tab)
```
Resolution & Presentation:
  Default Orientation: Landscape Left
  Allowed Orientations: Landscape Left + Right

Other Settings:
  Rendering:
    Color Space: Linear
    Auto Graphics API: OFF
    Graphics APIs: OpenGLES3 (remove Vulkan for wider compat, 
                   or keep Vulkan first for better performance)
  Minimum API Level: Android 7.0 (API 24)
  Target API Level: Android 13 (API 33) or higher
  Scripting Backend: IL2CPP
  Api Compatibility Level: .NET Standard 2.1
  Target Architectures: ARM64 ✅, ARMv7 ✅

Publishing Settings:
  Keystore: [create & use your keystore]
```

### Quality Settings (for Android)
```
Edit > Project Settings > Quality
Create "Android" quality level:
  Pixel Light Count: 2
  Shadows: Hard Shadows Only
  Shadow Resolution: Low
  Shadow Distance: 40
  Texture Quality: Full Res
  Anisotropic Textures: Per Texture
  Anti Aliasing: 2x
  Soft Particles: OFF
  Realtime Reflection Probes: OFF
  Billboards Face Camera: ON
  VSync Count: Don't Sync (use Application.targetFrameRate instead)
```

### Add to GameManager.Start():
```csharp
// Targeting 60 FPS on mobile
Application.targetFrameRate = 60;
Screen.sleepTimeout = SleepTimeout.NeverSleep;
```

---

## 9. PERFORMANCE OPTIMIZATION TIPS

### Rendering
- ✅ Use GPU Instancing on all repeated materials (enable in Material inspector)
- ✅ Combine static environment geometry using Mesh Baker or Unity's Static Batching
- ✅ Use LOD Groups on buildings (3 LOD levels: 100%, 50%, 25% triangle count)
- ✅ Limit shadow casters to obstacles and player only (Layer-based culling)
- ✅ Set Camera Far Clip Plane to 150 (beyond which environment is unrenderable)
- ✅ Use Occlusion Culling (bake with only static environment elements)

### Code
- ✅ All ObjectPool Get/Return calls replace Instantiate/Destroy (zero GC allocs in hot path)
- ✅ Cache component references in Awake() — never use GetComponent in Update()
- ✅ Use Animator parameter hashes (Animator.StringToHash) — already in PlayerController
- ✅ Avoid FindObjectOfType in Update() — cache refs at Start()
- ✅ Use `CompareTag()` not `tag ==` for string comparison (avoids allocation)

### Physics
- ✅ Use LayerMask filtering in Physics settings to minimize unnecessary collision checks
- ✅ Set CharacterController to simple capsule geometry
- ✅ Use Trigger colliders for coins/power-ups (cheaper than full physics colliders)
- ✅ Fixed Timestep: 0.02 (50 FPS physics) is fine for this game type

### Memory
- ✅ Compress all textures with ASTC for Android (Power of 2 dimensions required)
- ✅ Use Texture Atlases for environment props (reduces draw calls)
- ✅ AudioClips: use Compressed In Memory for music, Decompress On Load for short SFX
- ✅ Set Audio channel count to 24 max (Project Settings > Audio)

### Profiling
1. Connect Android device via USB
2. Open Profiler (Window > Analysis > Profiler)
3. Enable "Development Build" and "Autoconnect Profiler" in Build Settings
4. Monitor: CPU ms per frame (target <16ms for 60fps), GC Alloc per frame (target 0)
5. Use Frame Debugger to identify draw call batching issues

---

## 10. QUICK START CHECKLIST

- [ ] Create Unity 6 project with URP template
- [ ] Import TextMeshPro (Window > TextMeshPro > Import TMP Essentials)
- [ ] Create all folders per Folder Structure above
- [ ] Import/create all prefabs per Prefab Guide
- [ ] Set up Scene Hierarchy
- [ ] Assign all scripts to GameObjects
- [ ] Wire Inspector references (drag prefabs into script fields)
- [ ] Configure ObjectPool entries
- [ ] Set up Animator Controller with all states and parameters
- [ ] Set up Layers and Physics Matrix
- [ ] Add audio clips to AudioManager
- [ ] Switch Build Platform to Android
- [ ] Configure Android Player Settings
- [ ] Connect Android device, enable USB debugging
- [ ] Build & Run

---

*Generated for Unity 6 — SubwaySurfers-Style Endless Runner*
*All scripts: C# / .NET Standard 2.1 / IL2CPP compatible*
