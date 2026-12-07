#include <windows.h>
#include <objbase.h>

#include <d3d11.h>

#include <iterator>

#include "imgui.h"
#include "imgui_impl_win32.h"
#include "imgui_impl_dx11.h"

#include "AporiaAssets.h"
#include "AporiaConfig.h"
#include "AporiaMenu.h"
#include "AporiaQm.h"
#include "AporiaTheme.h"
#include "IGameBridge.h"
#include "Log.h"

// Forward declaration of the Win32 backend message handler.
extern IMGUI_IMPL_API LRESULT ImGui_ImplWin32_WndProcHandler(HWND hWnd, UINT msg, WPARAM wParam, LPARAM lParam);

namespace
{
    ID3D11Device*           g_Device = nullptr;
    ID3D11DeviceContext*    g_Context = nullptr;
    IDXGISwapChain*         g_SwapChain = nullptr;
    ID3D11RenderTargetView* g_RenderTarget = nullptr;

    bool g_SwapChainOccluded = false;
    UINT g_ResizeWidth = 0;
    UINT g_ResizeHeight = 0;

    AporiaGame::StubGameBridge g_GameBridge;

    void CreateRenderTarget()
    {
        ID3D11Texture2D* backBuffer = nullptr;
        if (SUCCEEDED(g_SwapChain->GetBuffer(0, IID_PPV_ARGS(&backBuffer))) && backBuffer != nullptr)
        {
            g_Device->CreateRenderTargetView(backBuffer, nullptr, &g_RenderTarget);
            backBuffer->Release();
        }
    }

    void CleanupRenderTarget()
    {
        if (g_RenderTarget != nullptr)
        {
            g_RenderTarget->Release();
            g_RenderTarget = nullptr;
        }
    }

    bool CreateDeviceD3D(HWND window)
    {
        DXGI_SWAP_CHAIN_DESC desc = {};
        desc.BufferCount = 2;
        desc.BufferDesc.Width = 0;
        desc.BufferDesc.Height = 0;
        desc.BufferDesc.Format = DXGI_FORMAT_R8G8B8A8_UNORM;
        desc.BufferDesc.RefreshRate.Numerator = 60;
        desc.BufferDesc.RefreshRate.Denominator = 1;
        desc.Flags = DXGI_SWAP_CHAIN_FLAG_ALLOW_MODE_SWITCH;
        desc.BufferUsage = DXGI_USAGE_RENDER_TARGET_OUTPUT;
        desc.OutputWindow = window;
        desc.SampleDesc.Count = 1;
        desc.Windowed = TRUE;
        desc.SwapEffect = DXGI_SWAP_EFFECT_DISCARD;

        const D3D_FEATURE_LEVEL featureLevels[] = { D3D_FEATURE_LEVEL_11_0, D3D_FEATURE_LEVEL_10_0 };
        D3D_FEATURE_LEVEL featureLevel = D3D_FEATURE_LEVEL_11_0;

        HRESULT result = D3D11CreateDeviceAndSwapChain(
            nullptr,
            D3D_DRIVER_TYPE_HARDWARE,
            nullptr,
            0,
            featureLevels,
            static_cast<UINT>(std::size(featureLevels)),
            D3D11_SDK_VERSION,
            &desc,
            &g_SwapChain,
            &g_Device,
            &featureLevel,
            &g_Context);

        if (result == DXGI_ERROR_UNSUPPORTED)
        {
            result = D3D11CreateDeviceAndSwapChain(
                nullptr,
                D3D_DRIVER_TYPE_WARP,
                nullptr,
                0,
                featureLevels,
                static_cast<UINT>(std::size(featureLevels)),
                D3D11_SDK_VERSION,
                &desc,
                &g_SwapChain,
                &g_Device,
                &featureLevel,
                &g_Context);
        }

        if (FAILED(result))
            return false;

        CreateRenderTarget();
        return true;
    }

    void CleanupDeviceD3D()
    {
        CleanupRenderTarget();

        if (g_SwapChain != nullptr) { g_SwapChain->Release(); g_SwapChain = nullptr; }
        if (g_Context != nullptr)   { g_Context->Release();   g_Context = nullptr; }
        if (g_Device != nullptr)    { g_Device->Release();    g_Device = nullptr; }
    }
}

LRESULT WINAPI WndProc(HWND hWnd, UINT msg, WPARAM wParam, LPARAM lParam)
{
    if (ImGui_ImplWin32_WndProcHandler(hWnd, msg, wParam, lParam))
        return true;

    switch (msg)
    {
    case WM_SIZE:
        if (wParam == SIZE_MINIMIZED)
            return 0;
        g_ResizeWidth = static_cast<UINT>(LOWORD(lParam));
        g_ResizeHeight = static_cast<UINT>(HIWORD(lParam));
        return 0;

    case WM_SYSCOMMAND:
        if ((wParam & 0xfff0) == SC_KEYMENU) // Disable ALT application menu
            return 0;
        break;

    case WM_DESTROY:
        PostQuitMessage(0);
        return 0;
    }

    return DefWindowProcW(hWnd, msg, wParam, lParam);
}

int APIENTRY wWinMain(HINSTANCE instance, HINSTANCE, LPWSTR, int)
{
    ImGui_ImplWin32_EnableDpiAwareness();

    const HRESULT comResult = CoInitializeEx(nullptr, COINIT_APARTMENTTHREADED);

    WNDCLASSEXW windowClass = {};
    windowClass.cbSize = sizeof(windowClass);
    windowClass.style = CS_CLASSDC;
    windowClass.lpfnWndProc = WndProc;
    windowClass.hInstance = instance;
    windowClass.hCursor = LoadCursor(nullptr, IDC_ARROW);
    windowClass.lpszClassName = L"AporiaStandalone";
    RegisterClassExW(&windowClass);

    const int windowWidth = 1280;
    const int windowHeight = 800;
    const int screenWidth = GetSystemMetrics(SM_CXSCREEN);
    const int screenHeight = GetSystemMetrics(SM_CYSCREEN);
    const int windowX = (screenWidth - windowWidth) / 2;
    const int windowY = (screenHeight - windowHeight) / 2;

    HWND window = CreateWindowW(
        windowClass.lpszClassName,
        L"APORIA",
        WS_OVERLAPPEDWINDOW,
        windowX,
        windowY,
        windowWidth,
        windowHeight,
        nullptr,
        nullptr,
        windowClass.hInstance,
        nullptr);

    if (window == nullptr)
        return 1;

    if (!CreateDeviceD3D(window))
    {
        CleanupDeviceD3D();
        DestroyWindow(window);
        UnregisterClassW(windowClass.lpszClassName, windowClass.hInstance);
        MessageBoxW(nullptr, L"Failed to create a Direct3D 11 device.", L"APORIA", MB_OK | MB_ICONERROR);
        return 1;
    }

    ShowWindow(window, SW_SHOWDEFAULT);
    UpdateWindow(window);

    IMGUI_CHECKVERSION();
    ImGui::CreateContext();

    ImGuiIO& io = ImGui::GetIO();
    io.ConfigFlags |= ImGuiConfigFlags_NavEnableKeyboard;
    io.IniFilename = nullptr; // window layout is not persisted; aporia.cfg holds state

    AporiaTheme::Apply();
    AporiaConfig::Load();

    ImGui_ImplWin32_Init(window);
    ImGui_ImplDX11_Init(g_Device, g_Context);

    AporiaAssets::Load(g_Device);

    AporiaGame::Bridge = &g_GameBridge;
    Log::Msg("Aporia standalone overlay ready. Insert = overlay, F1 = quick menu.");

    bool running = true;
    while (running)
    {
        MSG msg = {};
        while (PeekMessageW(&msg, nullptr, 0, 0, PM_REMOVE))
        {
            TranslateMessage(&msg);
            DispatchMessageW(&msg);

            if (msg.message == WM_QUIT)
                running = false;
        }

        if (!running)
            break;

        // Handle window being minimized / occluded.
        if (g_SwapChainOccluded && g_SwapChain->Present(0, DXGI_PRESENT_TEST) == DXGI_STATUS_OCCLUDED)
        {
            Sleep(10);
            continue;
        }
        g_SwapChainOccluded = false;

        if (g_ResizeWidth != 0 && g_ResizeHeight != 0)
        {
            CleanupRenderTarget();
            g_SwapChain->ResizeBuffers(0, g_ResizeWidth, g_ResizeHeight, DXGI_FORMAT_UNKNOWN, 0);
            g_ResizeWidth = 0;
            g_ResizeHeight = 0;
            CreateRenderTarget();
        }

        ImGui_ImplDX11_NewFrame();
        ImGui_ImplWin32_NewFrame();
        ImGui::NewFrame();

        if (!io.WantTextInput)
        {
            if (ImGui::IsKeyPressed(ImGuiKey_Insert, false))
                AporiaMenu::Visible = !AporiaMenu::Visible;

            if (ImGui::IsKeyPressed(ImGuiKey_F1, false))
                AporiaQm::PreviewOpen = !AporiaQm::PreviewOpen;
        }

        AporiaTheme::SyncAccent(AporiaConfig::Accent);

        AporiaMenu::DrawHud();
        if (AporiaMenu::Visible)
            AporiaMenu::DrawMain();
        AporiaQm::Draw();

        if (!AporiaMenu::Visible)
        {
            ImGui::SetNextWindowPos(ImVec2(14, io.DisplaySize.y - 34), ImGuiCond_Always);
            ImGui::SetNextWindowBgAlpha(0.45f);

            const ImGuiWindowFlags hintFlags =
                ImGuiWindowFlags_NoDecoration |
                ImGuiWindowFlags_NoMove |
                ImGuiWindowFlags_NoInputs |
                ImGuiWindowFlags_AlwaysAutoResize |
                ImGuiWindowFlags_NoSavedSettings |
                ImGuiWindowFlags_NoFocusOnAppearing;

            if (ImGui::Begin("##aporia_hint", nullptr, hintFlags))
                ImGui::TextDisabled("Insert: overlay   \xC2\xB7   F1: quick menu");
            ImGui::End();
        }

        ImGui::Render();

        const float clearColor[4] = { 0.019f, 0.019f, 0.031f, 1.00f };
        g_Context->OMSetRenderTargets(1, &g_RenderTarget, nullptr);
        g_Context->ClearRenderTargetView(g_RenderTarget, clearColor);
        ImGui_ImplDX11_RenderDrawData(ImGui::GetDrawData());

        const HRESULT present = g_SwapChain->Present(1, 0);
        g_SwapChainOccluded = (present == DXGI_STATUS_OCCLUDED);
    }

    AporiaAssets::Release();

    ImGui_ImplDX11_Shutdown();
    ImGui_ImplWin32_Shutdown();
    ImGui::DestroyContext();

    CleanupDeviceD3D();
    DestroyWindow(window);
    UnregisterClassW(windowClass.lpszClassName, windowClass.hInstance);

    if (SUCCEEDED(comResult))
        CoUninitialize();

    return 0;
}
