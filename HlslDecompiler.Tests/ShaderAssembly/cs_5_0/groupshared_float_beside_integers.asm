cs_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_structured t0, 16
dcl_resource_structured t1, 4
dcl_uav_structured u0, 16
dcl_input vThreadIDInGroupFlattened
dcl_temps 4
dcl_tgsm_structured g0, 36, 64
dcl_thread_group 64, 1, 1
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r0, vThreadIDInGroupFlattened.x, l(0), t0
and r0, r0, l(255, 255, 255, 255)
store_structured g0, vThreadIDInGroupFlattened.x, l(0), r0
iadd r1.x, vThreadIDInGroupFlattened.x, l(64)
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r1, r1.x, l(0), t0
and r1, r1, l(255, 255, 255, 255)
store_structured g0, vThreadIDInGroupFlattened.x, l(20), r1
ld_structured_indexable(structured_buffer, stride=4)(mixed,mixed,mixed,mixed) r2.x, vThreadIDInGroupFlattened.x, l(0), t1.x
mul r2.x, r2.x, l(3)
store_structured g0.x, vThreadIDInGroupFlattened.x, l(16), r2.x
sync_g_t
ult r2.y, vThreadIDInGroupFlattened.x, l(32)
if_nz r2.y
iadd r2.y, vThreadIDInGroupFlattened.x, l(32)
ld_structured r3, r2.y, l(0), g0
umin r0, r0, r3
ld_structured r3, r2.y, l(20), g0
umax r1, r1, r3
ld_structured r2.y, r2.y, l(16), g0.x
lt r2.x, r2.y, r2.x
swapc r0, r1, r2.x, r1, r0
store_structured g0, vThreadIDInGroupFlattened.x, l(0), r1
store_structured g0, vThreadIDInGroupFlattened.x, l(20), r0
endif
sync_g_t
and r0.x, vThreadIDInGroupFlattened.x, l(31)
ld_structured r1, r0.x, l(0), g0
ld_structured r0, r0.x, l(20), g0
imul null, r0, r0, l(3, 3, 3, 3)
xor r0, r0, r1
xor r1.x, vThreadIDInGroupFlattened.x, l(1)
ld_structured r1.x, r1.x, l(16), g0.x
mad r1.x, r1.x, l(0.5), l(1)
xor r0, r0, r1.x
store_structured u0, vThreadIDInGroupFlattened.x, l(0), r0
ret
