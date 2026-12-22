cs_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_texture2d (float,float,float,float) t0
dcl_uav_typed_texture2d (float,float,float,float) u0
dcl_input vThreadGroupID.xy
dcl_input vThreadIDInGroup.xy
dcl_input vThreadID.xy
dcl_temps 2
dcl_tgsm_structured g0, 68, 16
dcl_thread_group 16, 16, 1
mov r0.xy, vThreadID.xy
mov r0.zw, l(0, 0, 0, 0)
ld_indexable(texture2d)(float,float,float,float) r0.x, r0.x, t0.x
ishl r0.yz, vThreadIDInGroup.xy, l(0, 2, 2, 0)
store_structured g0.x, vThreadIDInGroup.y, r0.y, r0.x
sync_g_t
ld_structured r0.x, vThreadIDInGroup.x, r0.z, g0.x
imad r1, vThreadGroupID.yxxx, l(16, 16, 16, 16), vThreadIDInGroup.xyyy
store_uav_typed u0, r1, r0.x
ret
