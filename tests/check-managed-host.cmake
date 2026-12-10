string(REPLACE "/" "\\" native_plugin "${PLUGIN}")
execute_process(
    COMMAND "${HOST}" "${native_plugin}"
    RESULT_VARIABLE result
    OUTPUT_VARIABLE output
    ERROR_VARIABLE errors
)
string(FIND "${output}" "[VISE.NET] Managed host initialized." init)
string(FIND "${output}" "[VISE.NET] Managed tick completed." tick)
string(FIND "${output}" "[VISE.NET] Managed host shut down." shutdown)
string(FIND "${output}" "[HelloWorld] Loaded" mod_init)
string(FIND "${output}" "[HelloWorld] First tick." mod_tick)
string(FIND "${output}" "[HelloWorld] Shutdown after 2 tick(s)." mod_shutdown)
if(NOT result STREQUAL "0" OR mod_init LESS 0 OR init LESS_EQUAL mod_init OR mod_tick LESS_EQUAL init OR
   tick LESS_EQUAL mod_tick OR mod_shutdown LESS_EQUAL tick OR shutdown LESS_EQUAL mod_shutdown)
    message(FATAL_ERROR "Managed host lifecycle failed (${result}).\n${output}${errors}")
endif()
message(STATUS "${output}")

get_filename_component(plugin_dir "${PLUGIN}" DIRECTORY)
set(failure_dir "${plugin_dir}/lifecycle-checks")
file(MAKE_DIRECTORY "${failure_dir}")
file(COPY_FILE "${PLUGIN}" "${failure_dir}/Vise.NET.asi" ONLY_IF_DIFFERENT)
file(COPY_FILE "${plugin_dir}/nethost.dll" "${failure_dir}/nethost.dll" ONLY_IF_DIFFERENT)
string(REPLACE "/" "\\" failure_plugin "${failure_dir}/Vise.NET.asi")
execute_process(COMMAND "${CHECKS}" "${failure_plugin}" RESULT_VARIABLE result)
if(NOT result STREQUAL "0")
    message(FATAL_ERROR "VISE.NET native lifecycle checks failed (${result}).")
endif()
