#include "DotNetHost.hpp"

#define WIN32_LEAN_AND_MEAN
#include <Windows.h>

#include <filesystem>
#include <stdexcept>
#include <string_view>

namespace
{
    struct Session
    {
        const vise_host_api_v1* host = nullptr;
        vise_handle_t tick{};
        dotnet::Runtime runtime{};
        bool tick_reported = false;
        bool fiber_reported = false;
        bool tick_failed = false;
    };

    Session session;
    char module_anchor;

    void log(const vise_host_api_v1* host, vise_log_level_t level, std::string_view message) noexcept
    {
        host->log(host->ctx, level, {message.data(), message.size()});
    }

    std::filesystem::path module_directory()
    {
        HMODULE module = nullptr;
        if (!GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS |
                               GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT,
                               reinterpret_cast<LPCWSTR>(&module_anchor), &module))
            throw std::runtime_error("[VISE.NET] Could not locate the .asi module.");

        wchar_t path[32768];
        const auto length = GetModuleFileNameW(module, path, static_cast<DWORD>(std::size(path)));
        if (length == 0 || length == std::size(path))
            throw std::runtime_error("[VISE.NET] Could not read the .asi path.");

        return std::filesystem::path(std::wstring_view(path, length)).parent_path();
    }

    void VISE_CALL on_tick(void*, double delta_seconds) noexcept
    {
        if (!session.host || session.tick_failed)
            return;

        if (IsThreadAFiber())
        {
            if (!session.fiber_reported)
                log(session.host, VISE_LOG_WARN, "[VISE.NET] Managed tick skipped on a fiber.");
            session.fiber_reported = true;
            return;
        }

        if (session.runtime.tick(delta_seconds) != 0)
        {
            session.tick_failed = true;
            log(session.host, VISE_LOG_ERROR, "[VISE.NET] Managed tick failed. Further ticks are disabled.");
            return;
        }

        if (!session.tick_reported)
        {
            session.tick_reported = true;
            log(session.host, VISE_LOG_INFO, "[VISE.NET] Managed tick completed.");
        }
    }
}

VISE_PLUGIN_ENTRY(const vise_host_api_v1* host, vise_plugin_info_v1* info)
{
    if (!vise_host_compatible(host))
        return VISE_ERR_ABI_MISMATCH;
    if (!info || !host->log || !host->register_tick || !host->unregister_tick || !host->query_capability)
        return VISE_ERR_INVALID_ARG;
    if (session.host)
        return VISE_ERR_ALREADY_REGISTERED;
    if (IsThreadAFiber())
    {
        log(host, VISE_LOG_ERROR, "[VISE.NET] Managed initialization requires a non-fiber thread.");
        return VISE_ERR_UNAVAILABLE;
    }

    constexpr std::string_view tick_capability = "script_tick";
    int32_t has_ticks = 0;
    const auto query = host->query_capability(host->ctx, {tick_capability.data(), tick_capability.size()}, &has_ticks);
    if (query != VISE_OK)
        return query;
    if (!has_ticks)
        return VISE_ERR_NOT_SUPPORTED;

    Session candidate;
    const auto registration = host->register_tick(host->ctx, on_tick, nullptr, &candidate.tick);
    if (registration != VISE_OK)
        return registration;

    try
    {
        candidate.runtime.load(module_directory());
        if (candidate.runtime.initialize(host) != 0)
            throw std::runtime_error("[VISE.NET] Managed initialization failed.");
    }
    catch (const std::exception& error)
    {
        (void)host->unregister_tick(host->ctx, candidate.tick);
        log(host, VISE_LOG_ERROR, error.what());
        return VISE_ERR_INTERNAL;
    }
    catch (...)
    {
        (void)host->unregister_tick(host->ctx, candidate.tick);
        log(host, VISE_LOG_ERROR, "[VISE.NET] Unexpected startup failure.");
        return VISE_ERR_INTERNAL;
    }

    *info = {sizeof(*info), VISE_ABI_MAJOR, VISE_ABI_MINOR,
             {"VISE.NET", sizeof("VISE.NET") - 1}, {"0.1.0", sizeof("0.1.0") - 1}, {nullptr, 0}};
    candidate.host = host;
    session = candidate;
    log(host, VISE_LOG_INFO, "[VISE.NET] Managed host initialized.");
    return VISE_OK;
}

VISE_PLUGIN_SHUTDOWN(const vise_host_api_v1* host)
{
    if (!session.host || session.host != host)
        return;

    const auto status = host->unregister_tick(host->ctx, session.tick);
    if (status != VISE_OK && status != VISE_ERR_NOT_FOUND)
        log(host, VISE_LOG_WARN, "[VISE.NET] Tick unregistration failed.");

    if (IsThreadAFiber())
        log(host, VISE_LOG_WARN, "[VISE.NET] Managed shutdown skipped on a fiber.");
    else
    {
        session.runtime.shutdown();
        log(host, VISE_LOG_INFO, "[VISE.NET] Managed host shut down.");
    }
    session = {};
}
