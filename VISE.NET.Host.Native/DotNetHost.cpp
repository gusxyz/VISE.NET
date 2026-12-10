#include "DotNetHost.hpp"

#define WIN32_LEAN_AND_MEAN
#include <Windows.h>
#include <coreclr_delegates.h>
#include <hostfxr.h>
#include <nethost.h>

#include <format>
#include <iterator>
#include <memory>
#include <stdexcept>
#include <string_view>
#include <type_traits>

namespace dotnet
{
    void Runtime::load(const std::filesystem::path& directory)
    {
        wchar_t buffer[32768]{};
        size_t size = std::size(buffer);
        const int discovery = get_hostfxr_path(buffer, &size, nullptr);
        if (discovery != 0)
            throw std::runtime_error(std::format("[VISE.NET] nethost could not find hostfxr (0x{:08x}).",
                                                static_cast<unsigned>(discovery)));

        using Module = std::unique_ptr<std::remove_pointer_t<HMODULE>, decltype(&FreeLibrary)>;
        const Module fxr(LoadLibraryExW(buffer, nullptr, LOAD_LIBRARY_SEARCH_DLL_LOAD_DIR |
                                                       LOAD_LIBRARY_SEARCH_SYSTEM32), FreeLibrary);
        if (!fxr)
            throw std::runtime_error(std::format("[VISE.NET] Could not load hostfxr (Windows error {}).",
                                                GetLastError()));

        const auto initialize_runtime = reinterpret_cast<hostfxr_initialize_for_runtime_config_fn>(
            GetProcAddress(fxr.get(), "hostfxr_initialize_for_runtime_config"));
        const auto get_delegate = reinterpret_cast<hostfxr_get_runtime_delegate_fn>(
            GetProcAddress(fxr.get(), "hostfxr_get_runtime_delegate"));
        const auto close = reinterpret_cast<hostfxr_close_fn>(GetProcAddress(fxr.get(), "hostfxr_close"));
        if (!initialize_runtime || !get_delegate || !close)
            throw std::runtime_error("[VISE.NET] hostfxr is missing required exports.");

        const auto config = directory / L"VISE.NET.Host.Managed.runtimeconfig.json";
        const auto assembly = directory / L"VISE.NET.Host.Managed.dll";
        hostfxr_handle context = nullptr;
        int result = initialize_runtime(config.c_str(), nullptr, &context);
        constexpr int success_host_already_initialized = 1;
        if ((result != 0 && result != success_host_already_initialized) || !context)
        {
            if (context)
                close(context);
            throw std::runtime_error(std::format("[VISE.NET] hostfxr could not initialize .NET (0x{:08x}).",
                                                static_cast<unsigned>(result)));
        }

        void* loader = nullptr;
        result = get_delegate(context, hdt_load_assembly_and_get_function_pointer, &loader);
        close(context);
        if (result != 0 || !loader)
            throw std::runtime_error(std::format("[VISE.NET] Could not acquire the CoreCLR loader (0x{:08x}).",
                                                static_cast<unsigned>(result)));

        const auto load_assembly = reinterpret_cast<load_assembly_and_get_function_pointer_fn>(loader);
        constexpr auto type = L"VISE.NET.Host.Managed.EntryPoint, VISE.NET.Host.Managed";
        const auto resolve = [&](const wchar_t* method, std::string_view name)
        {
            void* pointer = nullptr;
            const int status = load_assembly(assembly.c_str(), type, method, UNMANAGEDCALLERSONLY_METHOD,
                                             nullptr, &pointer);
            if (status != 0 || !pointer)
                throw std::runtime_error(std::format("[VISE.NET] Could not resolve managed {} (0x{:08x}).",
                                                    name, static_cast<unsigned>(status)));
            return pointer;
        };

        *this = {
            reinterpret_cast<init_fn>(resolve(L"Initialize", "Initialize")),
            reinterpret_cast<tick_fn>(resolve(L"Tick", "Tick")),
            reinterpret_cast<shutdown_fn>(resolve(L"Shutdown", "Shutdown"))
        };
    }
}
