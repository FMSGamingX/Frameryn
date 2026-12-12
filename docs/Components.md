# Graphics providers

FMS Gaming · FMSGaming

The preview packages contain no vendor upscaler or frame generation binaries. The runtime inherits translation and provider integration from LarpCity. Presence checks, reported GPU features and the driver's final initialization are separate steps. No provider has been validated in a live game here.

**NVIDIA with Series S** can produce a black 3D scene when the title handles scaling, according to the [upstream build notes](https://github.com/larpcity/larp/blob/b2014581845b1d369efa3954cb7ce09650dea17b/README.md). If that happens, try a compatible external provider and confirm the scene renders correctly before collecting data.

| Feature | Preview behavior |
| --- | --- |
| Game scaling | Default. Off under Upscaler retains the title's built-in renderer. It may already scale internally. |
| Native input | Choose native under a compatible installed provider. Verify the actual input and output dimensions in the game. |
| DLSS Super Resolution | Requires a compatible RTX adapter and NVIDIA model in `Runtime\dlss`. |
| DLSS generation | The launcher offers 2× on detected RTX 40/50 models with the generation files and 3×/4× on detected RTX 50 models. The runtime can still decline. Other families need explicit capability validation. No unlockers are installed. |
| Reflex | The NVIDIA control requests off, on or boost. Boost may increase power. Verify latency with independent instrumentation. |
| FSR | Requires the AMD loader and upscaler in `Runtime\fsr`. A matching generator enables a 2× request. |
| MVFG | Inherited runtime interpolation on the bundled build with a supported active upscaler. Frame multiplication increases presents and can add latency. |
| Smooth Motion | Driver controlled. Frameryn makes no driver changes. Test independently and keep it off during base-rendering comparisons. |
| XeSS, ray reconstruction and dynamic resolution | No verified path in this build. Controls are omitted. Copying a DLL alone cannot supply motion vectors, synchronization, history handling or valid denoising inputs. |

## Optional local installation

Review the original [NVIDIA DLSS terms](https://github.com/NVIDIA/DLSS/blob/9981c6350dc58c0ce21f024fd65e31e851c31689/LICENSE.txt), [Streamline release](https://github.com/NVIDIA-RTX/Streamline/releases/tag/v2.14.16) or [AMD FidelityFX license](https://github.com/GPUOpen-LibrariesAndSDKs/FidelityFX-SDK/blob/7539ae8b6568ad29ed78a753404351daf3b5cca7/Kits/FidelityFX/docs/license.md) before using these local helpers. Run in the installed or portable application directory with PowerShell. Omit `-Install` for a preview of the source and file list. Select only components you are authorized to use.

```powershell
.\Tools\Components.ps1 -Component FSR -Install
.\Tools\Components.ps1 -Component DLSS -Install
.\Tools\Components.ps1 -Component DLSS-G -Install
```

The helper checks pinned downloads and vendor signatures and refuses to overwrite an existing folder. It stages files before activation. Close the game, reopen Graphics and choose a provider. If a check fails, leave the provider disabled. Download and SDK initialization have not been tested end-to-end. Optional components stay outside project release archives. The system-D3D12 build does not use a local Agility SDK.

## Verification resources

See [NVIDIA Smooth Motion](https://www.nvidia.com/en-us/geforce/news/gfecnt/20258/nvidia-app-global-dlss-overrides-rtx-40-series-smooth-motion/), [AMD FSR 3 integration](https://gpuopen.com/fidelityfx-super-resolution-3/), [Intel XeSS-FG integration](https://www.intel.com/content/www/us/en/developer/articles/technical/xess-fg-developer-guide.html) and the [upstream switch reference](https://github.com/larpcity/larp/blob/b2014581845b1d369efa3954cb7ce09650dea17b/docs/environment-variables.md). Test optical interpolation against a fixed-camera baseline plus rapid camera motion, particles, thin geometry, HUD elements and disocclusions. Record native, generated and displayed rates independently.
