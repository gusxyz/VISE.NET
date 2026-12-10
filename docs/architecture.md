# Hosting and ABI notes

VISE.NET targets VISE v0.3.2, commit `0f79f01ef49923bf59066a6fdee36971a5caaba3`, and its Windows x64 C ABI 1.1. The header has 32 native argument slots and four return slots, while the upstream ABI guide still lists 16 arguments. [vise.h](../VISE/sdk/include/vise.h)

## Hosting

The plugin checks the host table's size and version before using its function pointers. It registers one Cdecl tick callback and starts CoreCLR through nethost and hostfxr from `vise_plugin_init`, outside the loader lock. A failed startup rolls back the registration. Normal shutdown removes the callback before ending the managed session.

The VISE host keeps the API table alive through shutdown. Plugin metadata strings must stay valid while the plugin is loaded. Borrowed string views use a pointer and byte length. The tick handle contains an ID and generation. VISE can clear handles without calling shutdown after a failed init or a quarantined tick fault. [Offline core](../VISE/core/src/offline_core.cpp)

CoreCLR and the console are process-scoped. Managed mods share the host's assembly load context and SDK type identity. The host invalidates `ViseHost` when the session ends.

## Threading

VISE may dispatch ticks from the game script hook or a fallback timer. Overlay callbacks use a separate thread. Use the SDK from a VISE lifecycle callback. The bridge skips managed callbacks on Win32 fibers until that path has been verified. [Windows host](../VISE/core/src/core_dll.cpp)

## Checks

`./scripts/build.ps1 -OfflineSmoke` runs the pinned SDK host with HelloWorld and checks startup rollback. The native ABI probe compares sizes, alignments, and offsets against the C# bindings. The x64 host table is 88 bytes, and the 304-byte native call context places its arguments at byte 16 and returns at byte 272.
