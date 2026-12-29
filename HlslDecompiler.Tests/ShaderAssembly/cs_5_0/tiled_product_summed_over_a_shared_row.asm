cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_resource_structured t0, 16
dcl_resource_structured t1, 16
dcl_uav_structured u0, 16
dcl_input vThreadIDInGroup.xy
dcl_input vThreadID.xy
dcl_temps 5
dcl_tgsm_structured g0, 128, 8
dcl_tgsm_structured g1, 128, 8
dcl_thread_group 8, 8, 1
ishl r0.x, vThreadIDInGroup.x, l(4)
mov r1, l(0, 0, 0, 0)
mov r0.y, l(0)
loop
uge r0.z, r0.y, cb0[0].x
breakc_nz r0.z
imad r0.z, vThreadID.y, cb0[0].x, r0.y
iadd r0.z, r0.z, vThreadIDInGroup.x
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r2, r0.z, l(0), t0
store_structured g0, vThreadIDInGroup.y, r0.x, r2
iadd r0.z, r0.y, vThreadIDInGroup.y
imad r0.z, r0.z, cb0[0].x, vThreadID.x
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r2, r0.z, l(0), t1
store_structured g1, vThreadIDInGroup.y, r0.x, r2
sync_g_t
ld_structured r2, vThreadIDInGroup.y, l(0), g0
ld_structured r3, l(0), r0.x, g1
mad r2, r2, r3, r1
ld_structured r3, vThreadIDInGroup.y, l(16), g0
ld_structured r4, l(1), r0.x, g1
mad r2, r3, r4, r2
ld_structured r3, vThreadIDInGroup.y, l(32), g0
ld_structured r4, l(2), r0.x, g1
mad r2, r3, r4, r2
ld_structured r3, vThreadIDInGroup.y, l(48), g0
ld_structured r4, l(3), r0.x, g1
mad r2, r3, r4, r2
ld_structured r3, vThreadIDInGroup.y, l(64), g0
ld_structured r4, l(4), r0.x, g1
mad r2, r3, r4, r2
ld_structured r3, vThreadIDInGroup.y, l(80), g0
ld_structured r4, l(5), r0.x, g1
mad r2, r3, r4, r2
ld_structured r3, vThreadIDInGroup.y, l(96), g0
ld_structured r4, l(6), r0.x, g1
mad r2, r3, r4, r2
ld_structured r3, vThreadIDInGroup.y, l(112), g0
ld_structured r4, l(7), r0.x, g1
mad r1, r3, r4, r2
sync_g_t
iadd r0.y, r0.y, l(8)
endloop
imad r0.x, vThreadID.y, cb0[0].x, vThreadID.x
store_structured u0, r0.x, l(0), r1
ret
