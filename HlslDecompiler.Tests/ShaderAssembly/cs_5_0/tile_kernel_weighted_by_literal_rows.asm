cs_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_texture2d (float,float,float,float) t0
dcl_uav_typed_texture2d (float,float,float,float) u0
dcl_input vThreadIDInGroup.xy
dcl_input vThreadID.xy
dcl_temps 5
dcl_tgsm_structured g0, 160, 10
dcl_thread_group 8, 8, 1
mov r0.xy, vThreadID.xy
mov r0.zw, l(0, 0, 0, 0)
ld_indexable(texture2d)(float,float,float,float) r0, r0, t0
ishl r1.x, vThreadIDInGroup.x, l(4)
iadd r1.yz, r1.xx, l(0, 16, 32, 0)
iadd r2.xy, vThreadIDInGroup.yy, l(1, 2, 0, 0)
store_structured g0, r2.x, r1.y, r0
sync_g_t
ld_structured r0, vThreadIDInGroup.y, r1.y, g0
mul r0, r0, l(0.125, 0.125, 0.125, 0.125)
ld_structured r3, vThreadIDInGroup.y, r1.x, g0
mad r0, r3, l(0.0625, 0.0625, 0.0625, 0.0625), r0
ld_structured r3, vThreadIDInGroup.y, r1.z, g0
mad r0, r3, l(0.0625, 0.0625, 0.0625, 0.0625), r0
ld_structured r3, r2.x, r1.x, g0
ld_structured r4, r2.y, r1.x, g0
mad r0, r3, l(0.125, 0.125, 0.125, 0.125), r0
ld_structured r3, r2.x, r1.y, g0
mad r0, r3, l(0.25, 0.25, 0.25, 0.25), r0
ld_structured r3, r2.x, r1.z, g0
mad r0, r3, l(0.125, 0.125, 0.125, 0.125), r0
mad r0, r4, l(0.0625, 0.0625, 0.0625, 0.0625), r0
ld_structured r3, r2.y, r1.y, g0
ld_structured r1, r2.y, r1.z, g0
mad r0, r3, l(0.125, 0.125, 0.125, 0.125), r0
mad r0, r1, l(0.0625, 0.0625, 0.0625, 0.0625), r0
store_uav_typed u0, vThreadID.xyyy, r0
ret
