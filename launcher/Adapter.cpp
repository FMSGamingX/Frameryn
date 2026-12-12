// Frameryn • FMS Gaming (FMSGaming) • GPL-3.0-or-later
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <dxgi1_6.h>
#include <d3d12.h>
#include <wrl/client.h>
#include <cwchar>
using Microsoft::WRL::ComPtr;

struct Adapter {
    wchar_t name[128];
    unsigned vendor, mib, shader, tier, ray, lanesMin, lanesMax, hz, width, height, avx2, barriers;
};

extern "C" __declspec(dllexport) int probe(Adapter* out, int capacity) {
    ComPtr<IDXGIFactory6> factory;
    if (!out || FAILED(CreateDXGIFactory1(IID_PPV_ARGS(&factory)))) return 0;
    DEVMODEW screen{};
    screen.dmSize = sizeof(screen);
    EnumDisplaySettingsW(nullptr, ENUM_CURRENT_SETTINGS, &screen);
    int n = 0;
    for (UINT i = 0; n < capacity; ++i) {
        ComPtr<IDXGIAdapter1> adapter;
        if (FAILED(factory->EnumAdapterByGpuPreference(i, DXGI_GPU_PREFERENCE_HIGH_PERFORMANCE,
                                                      IID_PPV_ARGS(&adapter)))) break;
        DXGI_ADAPTER_DESC1 desc{};
        if (FAILED(adapter->GetDesc1(&desc)) || (desc.Flags & DXGI_ADAPTER_FLAG_SOFTWARE)) continue;
        auto& a = out[n++];
        a = {};
        std::wmemcpy(a.name, desc.Description, 127);
        a.vendor = desc.VendorId;
        a.mib = static_cast<unsigned>(desc.DedicatedVideoMemory >> 20);
        a.hz = screen.dmDisplayFrequency;
        a.width = screen.dmPelsWidth;
        a.height = screen.dmPelsHeight;
        a.avx2 = IsProcessorFeaturePresent(PF_AVX2_INSTRUCTIONS_AVAILABLE);
        ComPtr<ID3D12Device> device;
        if (FAILED(D3D12CreateDevice(adapter.Get(), D3D_FEATURE_LEVEL_12_0, IID_PPV_ARGS(&device)))) continue;
        D3D12_FEATURE_DATA_D3D12_OPTIONS12 options{};
        if (SUCCEEDED(device->CheckFeatureSupport(D3D12_FEATURE_D3D12_OPTIONS12, &options, sizeof(options))))
            a.barriers = options.EnhancedBarriersSupported;
        D3D12_FEATURE_DATA_D3D12_OPTIONS base{};
        D3D12_FEATURE_DATA_D3D12_OPTIONS1 waves{};
        D3D12_FEATURE_DATA_D3D12_OPTIONS5 ray{};
        for (int v = 0x69; v >= 0x60; --v) {
            D3D12_FEATURE_DATA_SHADER_MODEL sm{static_cast<D3D_SHADER_MODEL>(v)};
            if (SUCCEEDED(device->CheckFeatureSupport(D3D12_FEATURE_SHADER_MODEL, &sm, sizeof(sm)))) {
                a.shader = (sm.HighestShaderModel >> 4) * 10 + (sm.HighestShaderModel & 15);
                break;
            }
        }
        if (SUCCEEDED(device->CheckFeatureSupport(D3D12_FEATURE_D3D12_OPTIONS, &base, sizeof(base))))
            a.tier = base.ResourceBindingTier;
        if (SUCCEEDED(device->CheckFeatureSupport(D3D12_FEATURE_D3D12_OPTIONS1, &waves, sizeof(waves))) && waves.WaveOps) {
            a.lanesMin = waves.WaveLaneCountMin;
            a.lanesMax = waves.WaveLaneCountMax;
        }
        if (SUCCEEDED(device->CheckFeatureSupport(D3D12_FEATURE_D3D12_OPTIONS5, &ray, sizeof(ray))))
            a.ray = ray.RaytracingTier;
    }
    return n;
}
