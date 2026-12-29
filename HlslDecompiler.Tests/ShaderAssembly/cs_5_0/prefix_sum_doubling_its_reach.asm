cs_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_structured t0, 4
dcl_uav_structured u0, 4
dcl_input vThreadIDInGroupFlattened
dcl_input vThreadID.x
dcl_temps 3
dcl_tgsm_structured g0, 4, 256
dcl_thread_group 256, 1, 1
ld_structured_indexable(structured_buffer, stride=4)(mixed,mixed,mixed,mixed) r0.x, vThreadID.x, l(0), t0.x
store_structured g0.x, vThreadIDInGroupFlattened.x, l(0), r0.x
sync_g_t
iadd r1, vThreadIDInGroupFlattened.x, l(-1, -2, -4, -8)
ld_structured r0.y, r1.x, l(0), g0.x
sync_g_t
uge r2, vThreadIDInGroupFlattened.x, l(1, 2, 4, 8)
and r0.y, r0.y, r2.x
iadd r0.x, r0.y, r0.x
store_structured g0.x, vThreadIDInGroupFlattened.x, l(0), r0.x
sync_g_t
ld_structured r0.y, r1.y, l(0), g0.x
and r0.y, r0.y, r2.y
iadd r0.x, r0.y, r0.x
sync_g_t
store_structured g0.x, vThreadIDInGroupFlattened.x, l(0), r0.x
sync_g_t
ld_structured r0.y, r1.z, l(0), g0.x
and r0.y, r0.y, r2.z
iadd r0.x, r0.y, r0.x
sync_g_t
store_structured g0.x, vThreadIDInGroupFlattened.x, l(0), r0.x
sync_g_t
ld_structured r0.y, r1.w, l(0), g0.x
and r0.y, r0.y, r2.w
iadd r0.x, r0.y, r0.x
sync_g_t
store_structured g0.x, vThreadIDInGroupFlattened.x, l(0), r0.x
sync_g_t
iadd r1, vThreadIDInGroupFlattened.x, l(-16, -32, -64, -128)
ld_structured r0.y, r1.x, l(0), g0.x
sync_g_t
uge r2, vThreadIDInGroupFlattened.x, l(16, 32, 64, 128)
and r0.y, r0.y, r2.x
iadd r0.x, r0.y, r0.x
store_structured g0.x, vThreadIDInGroupFlattened.x, l(0), r0.x
sync_g_t
ld_structured r0.y, r1.y, l(0), g0.x
and r0.y, r0.y, r2.y
iadd r0.x, r0.y, r0.x
sync_g_t
store_structured g0.x, vThreadIDInGroupFlattened.x, l(0), r0.x
sync_g_t
ld_structured r0.y, r1.z, l(0), g0.x
and r0.y, r0.y, r2.z
iadd r0.x, r0.y, r0.x
sync_g_t
store_structured g0.x, vThreadIDInGroupFlattened.x, l(0), r0.x
sync_g_t
ld_structured r0.y, r1.w, l(0), g0.x
and r0.y, r0.y, r2.w
iadd r0.x, r0.y, r0.x
store_structured u0.x, vThreadID.x, l(0), r0.x
ret
