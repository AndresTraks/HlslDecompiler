cs_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_texture2d (float,float,float,float) t0
dcl_uav_typed_texture2d (uint,uint,uint,uint) u0
dcl_input vThreadIDInGroupFlattened
dcl_input vThreadGroupID.xy
dcl_input vThreadID.xy
dcl_temps 1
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
ld_raw r0.x, l(0), g0.x
ld_raw r0.y, l(0), g1.x
ieq r0.y, r0.x, r0.y
and r0.y, r0.y, l(-2147483648)
or r0.x, r0.y, r0.x
store_uav_typed u0, vThreadGroupID.xyyy, r0.x
endif
ret
