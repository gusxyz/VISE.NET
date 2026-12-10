cmake_minimum_required(VERSION 3.24)
project(ViseNet LANGUAGES C CXX)

set(CMAKE_EXPORT_COMPILE_COMMANDS ON)

if(NOT WIN32 OR NOT MSVC OR NOT CMAKE_CXX_COMPILER_ARCHITECTURE_ID STREQUAL "x64")
    message(FATAL_ERROR "VISE.NET requires the Windows x64 MSVC toolchain.")
endif()

if(NOT EXISTS "${CMAKE_CURRENT_SOURCE_DIR}/VISE/sdk/include/vise.h")
    message(FATAL_ERROR "The VISE SDK is missing. Run git submodule update --init --recursive.")
endif()

option(VISE_NET_BUILD_OFFLINE_SMOKE "Build the offline host, sample mods, and ABI tests" OFF)

function(add_vise_dependency)
    set(VISE_BUILD_CORE ${VISE_NET_BUILD_OFFLINE_SMOKE})
    set(VISE_ENABLE_IMGUI_OVERLAY OFF)
    set(BUILD_TESTING OFF)
    add_subdirectory(VISE EXCLUDE_FROM_ALL)
endfunction()

add_vise_dependency()
add_subdirectory(VISE.NET.Host.Native)

if(VISE_NET_BUILD_OFFLINE_SMOKE)
    enable_testing()
    add_subdirectory(VISE/hosts/offline-demo "${CMAKE_CURRENT_BINARY_DIR}/vise-offline" EXCLUDE_FROM_ALL)

    add_library(vise_sdk_consumer_c MODULE VISE/sdk/examples/consumer/plugin.c)
    target_link_libraries(vise_sdk_consumer_c PRIVATE vise::sdk)
    target_compile_features(vise_sdk_consumer_c PRIVATE c_std_11)

    add_library(vise_sdk_consumer_cpp MODULE VISE/sdk/examples/consumer/plugin.cpp)
    target_link_libraries(vise_sdk_consumer_cpp PRIVATE vise::sdk_cpp)

    foreach(example IN ITEMS vise_sdk_consumer_c vise_sdk_consumer_cpp)
        set_target_properties(${example} PROPERTIES SUFFIX ".asi")
        add_test(NAME ${example} COMMAND vise_sdk_host "$<TARGET_FILE:${example}>")
        set_tests_properties(${example} PROPERTIES TIMEOUT 15)
    endforeach()

    add_executable(vise_net_lifecycle_checks tests/plugin-lifecycle.cpp)
    target_link_libraries(vise_net_lifecycle_checks PRIVATE vise::sdk_cpp)
    target_include_directories(vise_net_lifecycle_checks PRIVATE "${PROJECT_SOURCE_DIR}/VISE/hosts")
    add_dependencies(vise_net_lifecycle_checks vise_host_native)

    add_test(NAME vise_net_managed_host
        COMMAND "${CMAKE_COMMAND}" "-DHOST=$<TARGET_FILE:vise_sdk_host>"
            "-DPLUGIN=$<TARGET_FILE:vise_host_native>"
            "-DCHECKS=$<TARGET_FILE:vise_net_lifecycle_checks>"
            -P "${PROJECT_SOURCE_DIR}/tests/check-managed-host.cmake")
    set_tests_properties(vise_net_managed_host PROPERTIES TIMEOUT 30)

    add_executable(vise_net_abi_probe tests/abi-probe.cpp)
    target_link_libraries(vise_net_abi_probe PRIVATE vise::sdk_cpp)
    set_target_properties(vise_net_abi_probe PROPERTIES
        MSVC_RUNTIME_LIBRARY "MultiThreaded$<$<CONFIG:Debug>:Debug>")
    find_program(DOTNET_TEST_EXECUTABLE NAMES dotnet REQUIRED)
    add_test(NAME vise_net_interop_sdk
        COMMAND "${CMAKE_COMMAND}" -E env "VISE_NATIVE_ABI_PROBE=$<TARGET_FILE:vise_net_abi_probe>"
            "${DOTNET_TEST_EXECUTABLE}" test "${PROJECT_SOURCE_DIR}/tests/VISE.NET.Tests/VISE.NET.Tests.csproj"
            --configuration "$<CONFIG>")
    set_tests_properties(vise_net_interop_sdk PROPERTIES
        WORKING_DIRECTORY "${PROJECT_SOURCE_DIR}" TIMEOUT 120)

    add_custom_target(vise_offline_smoke ALL
        DEPENDS vise_sdk_host vise_sdk_consumer_c vise_sdk_consumer_cpp)
endif()
