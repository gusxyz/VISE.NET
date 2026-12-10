#include "offline_module.hpp"

#include <vise.h>

#include <cstdio>

namespace
{
    struct Fixture
    {
        vise_status_t registration_result = VISE_OK;
        int registrations = 0;
        int removals = 0;
    };

    constexpr vise_handle_t tick_handle{1, 1};

    void VISE_CALL log(void*, vise_log_level_t, vise_str_view_t message)
    {
        std::fwrite(message.data, 1, message.len, stdout);
        std::fputc('\n', stdout);
    }

    vise_status_t VISE_CALL register_tick(void* ctx, vise_tick_fn, void*, vise_handle_t* out)
    {
        auto& fixture = *static_cast<Fixture*>(ctx);
        ++fixture.registrations;
        *out = tick_handle;
        return fixture.registration_result;
    }

    vise_status_t VISE_CALL unregister_tick(void* ctx, vise_handle_t handle)
    {
        if (handle.id != tick_handle.id || handle.generation != tick_handle.generation)
            return VISE_ERR_NOT_FOUND;
        ++static_cast<Fixture*>(ctx)->removals;
        return VISE_OK;
    }

    vise_status_t VISE_CALL query(void*, vise_str_view_t, int32_t* out)
    {
        *out = 1;
        return VISE_OK;
    }
}

int wmain(int argc, wchar_t** argv)
{
    if (argc != 2)
        return 1;
    OfflineModule module(argv[1]);
    const auto init = module.symbol<vise_plugin_entry_fn>("vise_plugin_init");
    const auto shutdown = module.symbol<vise_plugin_shutdown_fn>("vise_plugin_shutdown");
    if (!init || !shutdown)
        return 2;

    Fixture fixture;
    vise_host_api_v1 host{sizeof(host), VISE_ABI_MAJOR, VISE_ABI_MINOR, &fixture,
                         log, register_tick, unregister_tick, query};
    vise_plugin_info_v1 info{};
    ++host.abi_major;
    if (init(&host, &info) != VISE_ERR_ABI_MISMATCH || fixture.registrations != 0)
        return 3;

    host.abi_major = VISE_ABI_MAJOR;
    fixture.registration_result = VISE_ERR_OUT_OF_MEMORY;
    if (init(&host, &info) != VISE_ERR_OUT_OF_MEMORY || fixture.removals != 0)
        return 4;

    // The test stages the plugin and nethost without a managed runtime configuration.
    fixture.registration_result = VISE_OK;
    if (init(&host, &info) != VISE_ERR_INTERNAL || fixture.removals != 1)
        return 5;
    shutdown(&host);
    if (fixture.removals != 1)
        return 6;

    std::puts("VISE.NET rejected the incompatible ABI and rolled back failed managed startup.");
    return 0;
}
