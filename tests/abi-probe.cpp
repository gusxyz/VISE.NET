#include <vise.h>

#include <cstdio>

#define LAYOUT(type) std::printf(#type ".sizeof %zu\n" #type ".alignof %zu\n", sizeof(type), alignof(type))
#define FIELD(type, field) std::printf(#type "." #field " %zu\n", offsetof(type, field))

int main()
{
    LAYOUT(vise_status_t);
    LAYOUT(vise_log_level_t);

    LAYOUT(vise_str_view_t);
    FIELD(vise_str_view_t, data);
    FIELD(vise_str_view_t, len);

    LAYOUT(vise_handle_t);
    FIELD(vise_handle_t, id);
    FIELD(vise_handle_t, generation);

    LAYOUT(vise_native_ctx_v1);
    FIELD(vise_native_ctx_v1, size);
    FIELD(vise_native_ctx_v1, arg_count);
    FIELD(vise_native_ctx_v1, return_count);
    FIELD(vise_native_ctx_v1, flags);
    FIELD(vise_native_ctx_v1, args);
    FIELD(vise_native_ctx_v1, returns);

    LAYOUT(vise_host_api_v1);
    FIELD(vise_host_api_v1, size);
    FIELD(vise_host_api_v1, abi_major);
    FIELD(vise_host_api_v1, abi_minor);
    FIELD(vise_host_api_v1, ctx);
    FIELD(vise_host_api_v1, log);
    FIELD(vise_host_api_v1, register_tick);
    FIELD(vise_host_api_v1, unregister_tick);
    FIELD(vise_host_api_v1, query_capability);
    FIELD(vise_host_api_v1, register_ui);
    FIELD(vise_host_api_v1, unregister_ui);
    FIELD(vise_host_api_v1, invoke_native);
    FIELD(vise_host_api_v1, invoke_interface);
    FIELD(vise_host_api_v1, resolve_native_name);

    LAYOUT(vise_plugin_info_v1);
    FIELD(vise_plugin_info_v1, size);
    FIELD(vise_plugin_info_v1, abi_major);
    FIELD(vise_plugin_info_v1, abi_minor);
    FIELD(vise_plugin_info_v1, name);
    FIELD(vise_plugin_info_v1, version);
    FIELD(vise_plugin_info_v1, author);

    std::printf("VISE_ABI_MAJOR %d\nVISE_ABI_MINOR %d\n", VISE_ABI_MAJOR, VISE_ABI_MINOR);
    std::printf("VISE_NATIVE_MAX_ARGS %u\nVISE_NATIVE_MAX_RETURNS %u\n",
                VISE_NATIVE_MAX_ARGS, VISE_NATIVE_MAX_RETURNS);
}
