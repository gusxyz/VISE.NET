find_program(DOTNET_EXECUTABLE NAMES dotnet REQUIRED)
execute_process(
    COMMAND "${DOTNET_EXECUTABLE}" msbuild
        "${PROJECT_SOURCE_DIR}/VISE.NET.Host.Managed/VISE.NET.Host.Managed.csproj"
        -nologo -target:ProcessFrameworkReferences
        -property:RuntimeIdentifier=win-x64 -property:UseAppHost=true -getItem:AppHostPack
    WORKING_DIRECTORY "${PROJECT_SOURCE_DIR}"
    RESULT_VARIABLE host_pack_result
    OUTPUT_VARIABLE host_pack_json
    ERROR_VARIABLE host_pack_error
)
if(NOT host_pack_result STREQUAL "0")
    message(FATAL_ERROR "Unable to query the .NET SDK for the win-x64 host pack.\n${host_pack_json}${host_pack_error}")
endif()

string(JSON app_host ERROR_VARIABLE host_pack_error GET "${host_pack_json}" Items AppHostPack 0 Path)
if(host_pack_error OR NOT EXISTS "${app_host}")
    message(FATAL_ERROR "Install the win-x64 host pack for the .NET 10 SDK selected by global.json.")
endif()
get_filename_component(host_pack_dir "${app_host}" DIRECTORY)

set(bundle_dir "${CMAKE_CURRENT_BINARY_DIR}/$<CONFIG>")
add_library(vise_host_native MODULE Plugin.cpp DotNetHost.cpp DotNetHost.hpp)
set_target_properties(vise_host_native PROPERTIES
    OUTPUT_NAME Vise.NET
    PREFIX ""
    SUFFIX ".asi"
    LIBRARY_OUTPUT_DIRECTORY "${bundle_dir}"
    RUNTIME_OUTPUT_DIRECTORY "${bundle_dir}"
    MSVC_RUNTIME_LIBRARY "MultiThreaded$<$<CONFIG:Debug>:Debug>"
    CXX_EXTENSIONS OFF
)
target_compile_features(vise_host_native PUBLIC cxx_std_20)
target_link_libraries(vise_host_native
    PUBLIC vise::sdk
    PRIVATE "${host_pack_dir}/nethost.lib"
)
target_include_directories(vise_host_native PRIVATE "${host_pack_dir}")

add_custom_target(vise_host_managed
    COMMAND "${DOTNET_EXECUTABLE}" build
        "${PROJECT_SOURCE_DIR}/VISE.NET.Host.Managed/VISE.NET.Host.Managed.csproj"
        --configuration "$<CONFIG>" --output "${bundle_dir}"
    COMMAND "${CMAKE_COMMAND}" -E copy_if_different "${host_pack_dir}/nethost.dll" "${bundle_dir}/nethost.dll"
    WORKING_DIRECTORY "${PROJECT_SOURCE_DIR}"
    VERBATIM
)
add_dependencies(vise_host_native vise_host_managed)

if(VISE_NET_BUILD_OFFLINE_SMOKE)
    set(example_dir "${CMAKE_CURRENT_BINARY_DIR}/hello-world/$<CONFIG>")
    add_custom_target(vise_hello_world ALL
        COMMAND "${DOTNET_EXECUTABLE}" build
            "${PROJECT_SOURCE_DIR}/examples/HelloWorld/Vise.Examples.HelloWorld.csproj"
            --configuration "$<CONFIG>" --output "${example_dir}"
        COMMAND "${CMAKE_COMMAND}" -E make_directory "${bundle_dir}/managed-mods"
        COMMAND "${CMAKE_COMMAND}" -E copy_if_different
            "${example_dir}/Vise.Examples.HelloWorld.dll" "${bundle_dir}/managed-mods/"
        WORKING_DIRECTORY "${PROJECT_SOURCE_DIR}"
        VERBATIM
    )
    add_dependencies(vise_hello_world vise_host_native)
endif()
