#pragma once

#include <filesystem>
#include <vise.h>

namespace dotnet
{
    using init_fn = int(__cdecl*)(
        const vise_host_api_v1*);

    using tick_fn = int(__cdecl*)(double);
    using shutdown_fn = void(__cdecl*)();

    struct Runtime
    {
        init_fn initialize = nullptr;
        tick_fn tick = nullptr;
        shutdown_fn shutdown = nullptr;

        void load(const std::filesystem::path& directory);
    };
}