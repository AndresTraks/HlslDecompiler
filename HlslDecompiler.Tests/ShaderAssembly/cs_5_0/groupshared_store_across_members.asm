cs_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_structured t0, 16
dcl_uav_structured u0, 16
dcl_input vThreadIDInGroupFlattened
dcl_temps 3
dcl_tgsm_structured g0, 72, 8
dcl_thread_group 8, 1, 1
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r0, vThreadIDInGroupFlattened.x, l(0), t0
store_structured g0.x, vThreadIDInGroupFlattened.x, l(0), r0.w
add r0.w, r0.y, r0.x
store_structured g0, vThreadIDInGroupFlattened.x, l(12), r0
sync_g_t
iadd r0.xy, vThreadIDInGroupFlattened.xx, l(1, 2, 0, 0)
and r0.xy, r0.xy, l(7, 7, 0, 0)
ld_structured r1, r0.x, l(12), g0
ld_structured r2.x, r0.x, l(0), g0.x
mul r1.yz, r1.yz, r2.xx
store_structured u0, vThreadIDInGroupFlattened.x, l(0), r1
ld_structured r2.yzw, r0.xxx, l(12), g0.xyz
ld_structured r0.x, r0.y, l(12), g0.x
iadd r0.yz, vThreadIDInGroupFlattened.xx, l(0, 8, 16, 0)
store_structured u0, r0.y, l(0), r2.xwzy
store_structured u0, r0.z, l(0), r0.x
ret
