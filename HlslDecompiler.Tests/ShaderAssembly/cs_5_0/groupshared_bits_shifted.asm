cs_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_structured t0, 16
dcl_resource_structured t1, 4
dcl_uav_structured u0, 16
dcl_input vThreadIDInGroupFlattened
dcl_temps 2
dcl_tgsm_structured g0, 48, 64
dcl_thread_group 64, 1, 1
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r0.x, vThreadIDInGroupFlattened.x, l(0), t0.x
store_structured g0.x, vThreadIDInGroupFlattened.x, l(0), r0.x
ld_structured_indexable(structured_buffer, stride=4)(mixed,mixed,mixed,mixed) r0.x, vThreadIDInGroupFlattened.x, l(0), t1.x
mul r0.x, r0.x, l(3)
store_structured g0.x, vThreadIDInGroupFlattened.x, l(16), r0.x
iadd r0.x, vThreadIDInGroupFlattened.x, l(64)
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r0.xyz, r0.xxx, l(0), t0.xyz
store_structured g0.xyz, vThreadIDInGroupFlattened.xxx, l(32), r0.xyz
sync_g_t
bfi r0.x, l(4), l(0), l(1), vThreadIDInGroupFlattened.x
ld_structured r0.y, r0.x, l(32), g0.x
ld_structured r0.x, r0.x, l(40), g0.x
ishl r0.xy, r0.xy, l(9, 5, 0, 0)
and r0.xy, r0.xy, l(122880, 7680, 0, 0)
and r0.z, vThreadIDInGroupFlattened.x, l(48)
ld_structured r1.xy, r0.zz, l(32), g0.xy
ishl r0.w, r1.x, l(1)
ubfe r1.x, l(1), l(7), r1.y
iadd r1.y, r0.x, r1.x
and r0.x, r0.w, l(480)
iadd r0.x, r0.x, l(1)
iadd r0.x, r0.y, r0.x
iadd r0.y, r0.z, l(2)
ld_structured r0.y, r0.y, l(36), g0.x
ishl r0.y, r0.y, l(25)
bfi r1.x, l(29), l(0), r0.x, r0.y
ld_structured r0.x, r0.z, l(16), g0.x
ld_structured r1.w, r0.z, l(0), g0.x
add r1.z, r0.x, l(1)
store_structured u0, vThreadIDInGroupFlattened.x, l(0), r1
ret
