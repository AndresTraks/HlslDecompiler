cs_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_texture2d (float,float,float,float) t0
dcl_uav_raw u0
dcl_input vThreadIDInGroupFlattened
dcl_input vThreadGroupID.xy
dcl_input vThreadID.xy
dcl_temps 2
dcl_tgsm_raw g0, 4
dcl_tgsm_raw g1, 4
dcl_thread_group 16, 16, 1
if_z vThreadIDInGroupFlattened.x
store_raw g0.x, l(0), l(2139095039)
store_raw g1.x, l(0), l(0)
endif
sync_g_t
mov r0.xy, vThreadID.xy
mov r0.zw, l(0, 0, 0, 0)
ld_indexable(texture2d)(float,float,float,float) r0.x, r0.x, t0.x
atomic_umin g0, l(0), r0.x
atomic_umax g1, l(0), r0.x
sync_g_t
if_z vThreadIDInGroupFlattened.x
imad r0.x, vThreadGroupID.y, l(80), vThreadGroupID.x
ishl r0.x, r0.x, l(3)
ld_raw r1.x, l(0), g0.x
ld_raw r1.y, l(0), g1.x
store_raw u0.xy, r0.xx, r1.xy
endif
ret
