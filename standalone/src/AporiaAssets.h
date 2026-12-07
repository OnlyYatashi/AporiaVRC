#pragma once

struct ID3D11Device;
struct ID3D11ShaderResourceView;

namespace AporiaAssets
{
    struct Texture
    {
        ID3D11ShaderResourceView* srv = nullptr;
        int width = 0;
        int height = 0;

        bool ok() const { return srv != nullptr; }
    };

    // Decodes assets/aporia_logo.png and assets/aporia_mark.png through WIC and
    // uploads them as D3D11 shader resource views.
    bool Load(ID3D11Device* device);
    void Release();

    const Texture& Logo();
    const Texture& Mark();
}
