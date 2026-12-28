cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[5], immediateIndexed
dcl_resource_texture2d (float,float,float,float) t0
dcl_uav_typed_texture2d (float,float,float,float) u0
dcl_input vThreadIDInGroup.y
dcl_input vThreadID.xy
dcl_temps 3
dcl_tgsm_structured g0, 16, 68
dcl_thread_group 1, 64, 1
iadd r0.x, vThreadID.y, l(-2)
mov r0.y, vThreadID.x
mov r0.z, l(0)
ld_indexable(texture2d)(float,float,float,float) r1, r0.yxzz, t0
store_structured g0, vThreadIDInGroup.y, l(0), r1
ult r0.x, vThreadIDInGroup.y, l(4)
if_nz r0.x
iadd r0.x, vThreadIDInGroup.y, l(64)
iadd r0.w, vThreadID.y, l(62)
ld_indexable(texture2d)(float,float,float,float) r1, r0.ywzz, t0
store_structured g0, r0.x, l(0), r1
endif
sync_g_t
ld_structured r0, vThreadIDInGroup.y, l(0), g0
iadd r1, vThreadIDInGroup.y, l(1, 2, 3, 4)
ld_structured r2, r1.x, l(0), g0
mul r2, r2, cb0[1].x
mad r0, r0, cb0[0].x, r2
ld_structured r2, r1.y, l(0), g0
mad r0, r2, cb0[2].x, r0
ld_structured r2, r1.z, l(0), g0
mad r0, r2, cb0[3].x, r0
ld_structured r1, r1.w, l(0), g0
mad r0, r1, cb0[4].x, r0
store_uav_typed u0, vThreadID.xyyy, r0
ret
