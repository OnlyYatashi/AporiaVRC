#include "AporiaAssets.h"

#include <windows.h>
#include <objbase.h>

#include <d3d11.h>
#include <wincodec.h>
#include <wrl/client.h>

#include <iterator>
#include <string>
#include <vector>

#include "Log.h"

using Microsoft::WRL::ComPtr;

namespace
{
    AporiaAssets::Texture g_Logo;
    AporiaAssets::Texture g_Mark;

    std::wstring ExeDirectory()
    {
        wchar_t buffer[MAX_PATH * 2] = {};
        const DWORD length = GetModuleFileNameW(nullptr, buffer, static_cast<DWORD>(std::size(buffer)));
        std::wstring path(buffer, length);

        const std::wstring::size_type slash = path.find_last_of(L"\\/");
        if (slash != std::wstring::npos)
            path.erase(slash);
        else
            path = L".";

        return path;
    }

    std::wstring Widen(const char* text)
    {
        if (text == nullptr || *text == '\0')
            return {};

        const int count = MultiByteToWideChar(CP_UTF8, 0, text, -1, nullptr, 0);
        if (count <= 0)
            return {};

        std::wstring wide(static_cast<std::size_t>(count), L'\0');
        MultiByteToWideChar(CP_UTF8, 0, text, -1, wide.data(), count);
        wide.resize(static_cast<std::size_t>(count - 1));
        return wide;
    }

    bool FileExists(const std::wstring& path)
    {
        const DWORD attributes = GetFileAttributesW(path.c_str());
        return attributes != INVALID_FILE_ATTRIBUTES && (attributes & FILE_ATTRIBUTE_DIRECTORY) == 0;
    }

    std::wstring FindAsset(const wchar_t* name)
    {
        const std::wstring exe = ExeDirectory();

        std::vector<std::wstring> candidates;
        candidates.push_back(exe + L"\\assets\\" + name);
        candidates.push_back(exe + L"\\" + name);

#ifdef APORIA_SOURCE_ASSETS
        candidates.push_back(Widen(APORIA_SOURCE_ASSETS) + L"\\" + name);
#endif

        for (const std::wstring& candidate : candidates)
        {
            if (FileExists(candidate))
                return candidate;
        }

        return candidates.front();
    }

    ID3D11ShaderResourceView* LoadPng(ID3D11Device* device, const std::wstring& path, int& outWidth, int& outHeight)
    {
        ComPtr<IWICImagingFactory> factory;
        HRESULT hr = CoCreateInstance(
            CLSID_WICImagingFactory,
            nullptr,
            CLSCTX_INPROC_SERVER,
            IID_PPV_ARGS(factory.GetAddressOf()));

        if (FAILED(hr))
        {
            Log::Warn("Aporia: WIC factory unavailable.");
            return nullptr;
        }

        ComPtr<IWICBitmapDecoder> decoder;
        hr = factory->CreateDecoderFromFilename(
            path.c_str(),
            nullptr,
            GENERIC_READ,
            WICDecodeMetadataCacheOnLoad,
            decoder.GetAddressOf());

        if (FAILED(hr))
        {
            Log::Warn("Aporia: could not open a PNG asset.");
            return nullptr;
        }

        ComPtr<IWICBitmapFrameDecode> frame;
        hr = decoder->GetFrame(0, frame.GetAddressOf());
        if (FAILED(hr))
            return nullptr;

        ComPtr<IWICFormatConverter> converter;
        hr = factory->CreateFormatConverter(converter.GetAddressOf());
        if (FAILED(hr))
            return nullptr;

        hr = converter->Initialize(
            frame.Get(),
            GUID_WICPixelFormat32bppRGBA,
            WICBitmapDitherTypeNone,
            nullptr,
            0.0,
            WICBitmapPaletteTypeCustom);

        if (FAILED(hr))
            return nullptr;

        UINT width = 0;
        UINT height = 0;
        converter->GetSize(&width, &height);

        if (width == 0 || height == 0)
            return nullptr;

        const UINT stride = width * 4;
        std::vector<BYTE> pixels(static_cast<std::size_t>(stride) * height);
        hr = converter->CopyPixels(nullptr, stride, static_cast<UINT>(pixels.size()), pixels.data());
        if (FAILED(hr))
            return nullptr;

        D3D11_TEXTURE2D_DESC desc = {};
        desc.Width = width;
        desc.Height = height;
        desc.MipLevels = 1;
        desc.ArraySize = 1;
        desc.Format = DXGI_FORMAT_R8G8B8A8_UNORM;
        desc.SampleDesc.Count = 1;
        desc.Usage = D3D11_USAGE_DEFAULT;
        desc.BindFlags = D3D11_BIND_SHADER_RESOURCE;

        D3D11_SUBRESOURCE_DATA subresource = {};
        subresource.pSysMem = pixels.data();
        subresource.SysMemPitch = stride;

        ComPtr<ID3D11Texture2D> texture;
        hr = device->CreateTexture2D(&desc, &subresource, texture.GetAddressOf());
        if (FAILED(hr))
            return nullptr;

        D3D11_SHADER_RESOURCE_VIEW_DESC viewDesc = {};
        viewDesc.Format = desc.Format;
        viewDesc.ViewDimension = D3D11_SRV_DIMENSION_TEXTURE2D;
        viewDesc.Texture2D.MipLevels = 1;

        ComPtr<ID3D11ShaderResourceView> view;
        hr = device->CreateShaderResourceView(texture.Get(), &viewDesc, view.GetAddressOf());
        if (FAILED(hr))
            return nullptr;

        outWidth = static_cast<int>(width);
        outHeight = static_cast<int>(height);
        return view.Detach();
    }
}

namespace AporiaAssets
{
    bool Load(ID3D11Device* device)
    {
        Release();

        if (device == nullptr)
            return false;

        const std::wstring logoPath = FindAsset(L"aporia_logo.png");
        g_Logo.srv = LoadPng(device, logoPath, g_Logo.width, g_Logo.height);

        const std::wstring markPath = FindAsset(L"aporia_mark.png");
        g_Mark.srv = LoadPng(device, markPath, g_Mark.width, g_Mark.height);

        Log::Msg("Aporia assets loaded (logo " + std::to_string(g_Logo.width) + "x" + std::to_string(g_Logo.height) +
                 ", mark " + std::string(g_Mark.ok() ? "ok" : "missing") + ").");

        return g_Logo.ok() || g_Mark.ok();
    }

    void Release()
    {
        if (g_Logo.srv != nullptr)
        {
            g_Logo.srv->Release();
            g_Logo = {};
        }

        if (g_Mark.srv != nullptr)
        {
            g_Mark.srv->Release();
            g_Mark = {};
        }
    }

    const Texture& Logo() { return g_Logo; }
    const Texture& Mark() { return g_Mark; }
}
