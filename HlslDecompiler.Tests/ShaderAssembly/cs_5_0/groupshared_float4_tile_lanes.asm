cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_uav_typed_texture2d (float,float,float,float) u0
dcl_input vThreadIDInGroup.xy
dcl_input vThreadID.xy
dcl_temps 2
dcl_tgsm_structured g0, 128, 8
dcl_thread_group 8, 8, 1
ishl r0.x, vThreadIDInGroup.x, l(4)
utof r1, vThreadID.xyxy
store_structured g0, vThreadIDInGroup.y, r0.x, r1
sync_g_t
iadd r0.xyz, vThreadIDInGroup.xyx, l(1, 1, 7, 0)
and r0.y, r0.y, l(7)
bfi r0.xz, l(3, 0, 3, 0), l(4, 0, 4, 0), r0.xz, l(0, 0, 8, 0)
ld_structured r1, r0.y, r0.x, g0
ld_structured r0.xy, vThreadIDInGroup.yy, r0.zz, g0.xy
mul r0.zw, r1.xx, r0.xy
mad r0, r1, cb0[0].x, r0
store_uav_typed u0, vThreadID.xyyy, r0
ret
