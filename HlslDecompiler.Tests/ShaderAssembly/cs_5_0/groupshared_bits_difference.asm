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
store_structured g0, vThreadIDInGroupFlattened.x, l(0), r0
ld_structured_indexable(structured_buffer, stride=4)(mixed,mixed,mixed,mixed) r0.x, vThreadIDInGroupFlattened.x, l(0), t1.x
mul r0.x, r0.x, l(3)
iadd r1.xy, vThreadIDInGroupFlattened.xx, l(64, 128, 0, 0)
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r2, r1.x, l(0), t0
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r1, r1.y, l(0), t0
mov r0.yzw, r2.xyz
store_structured g0, vThreadIDInGroupFlattened.x, l(16), r0
store_structured g0.x, vThreadIDInGroupFlattened.x, l(32), r2.w
sync_g_t
and r0.x, vThreadIDInGroupFlattened.x, l(48)
ld_structured r2, r0.x, l(0), g0
ld_structured r3, r0.x, l(20), g0
ld_structured r0.x, r0.x, l(16), g0.x
add r0.z, r0.x, l(1)
iadd r2, r2, -r3
iadd r1, r1, -r3
imul null, r1.xyw, r2.xyw, r1.xyw
iadd r1.x, r1.y, r1.x
mov r0.y, r1.w
imad r0.x, r1.z, r2.z, r1.x
bfi r1.x, l(4), l(0), l(1), vThreadIDInGroupFlattened.x
ld_structured r1.x, r1.x, l(4), g0.x
iadd r0.w, r1.x, l(7)
store_structured u0, vThreadIDInGroupFlattened.x, l(0), r0
ret
