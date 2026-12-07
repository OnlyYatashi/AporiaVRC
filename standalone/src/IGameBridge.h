#pragma once

#include <string>
#include <vector>

// Seam for future game integration. The standalone build ships StubGameBridge,
// which reports "not connected"; a real client would implement this interface
// against its own runtime instead of touching the UI code.
namespace AporiaGame
{
    struct PlayerInfo
    {
        std::string Name;
        int PingMs = 0;
        bool IsMaster = false;
    };

    class IGameBridge
    {
    public:
        virtual ~IGameBridge() = default;

        virtual const char* Name() const = 0;
        virtual bool IsConnected() const = 0;
        virtual int PlayerCount() const = 0;
        virtual const std::vector<PlayerInfo>& Players() const = 0;
    };

    class StubGameBridge final : public IGameBridge
    {
    public:
        const char* Name() const override { return "Standalone (no game attached)"; }
        bool IsConnected() const override { return false; }
        int PlayerCount() const override { return 0; }
        const std::vector<PlayerInfo>& Players() const override { return Players_; }

    private:
        std::vector<PlayerInfo> Players_;
    };

    inline IGameBridge* Bridge = nullptr;
}
