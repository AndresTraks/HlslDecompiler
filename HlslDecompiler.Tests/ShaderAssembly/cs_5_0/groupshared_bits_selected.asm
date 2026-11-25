cs_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_structured t0, 16
dcl_resource_structured t1, 4
dcl_uav_structured u0, 16
dcl_input vThreadIDInGroupFlattened
dcl_temps 5
dcl_tgsm_structured g0, 36, 64
dcl_thread_group 64, 1, 1
iadd r0.xy, vThreadIDInGroupFlattened.xx, l(64, 128, 0, 0)
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r1, r0.x, l(0), t0
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r0.x, r0.y, l(0), t0.x
ult r0.x, l(5), r0.x
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r2, vThreadIDInGroupFlattened.x, l(0), t0
iadd r3, r1, -r2
imul null, r0.yz, r3.xy, r3.xy
iadd r0.y, r0.z, r0.y
imad r0.y, r3.z, r3.z, r0.y
imad r0.y, r3.w, r3.w, r0.y
ilt r0.y, l(7), r0.y
swapc r3, r4, r0.y, r1, r2
movc r2, r0.x, r4, r2
movc r0, r0.x, r3, r1
store_structured g0, vThreadIDInGroupFlattened.x, l(20), r2
store_structured g0, vThreadIDInGroupFlattened.x, l(0), r0
sync_g_t
xor r0.xy, vThreadIDInGroupFlattened.xx, l(1, 2, 0, 0)
ld_structured r1, r0.y, l(0), g0
ld_structured r0, r0.x, l(20), g0
imul null, r1, r1, l(3, 3, 3, 3)
xor r0, r0, r1
ld_structured_indexable(structured_buffer, stride=4)(mixed,mixed,mixed,mixed) r1.x, vThreadIDInGroupFlattened.x, l(0), t1.x
mad r1.x, r1.x, l(3), l(1)
xor r0, r0, r1.x
store_structured u0, vThreadIDInGroupFlattened.x, l(0), r0
ret
