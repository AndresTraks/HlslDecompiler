cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_resource_texture2d (float,float,float,float) t0
dcl_uav_typed_texture2d (float,float,float,float) u0
dcl_uav_structured u1, 4
dcl_uav_raw u2
dcl_input vThreadIDInGroupFlattened
dcl_input vThreadID.xy
dcl_temps 2
dcl_tgsm_structured g0, 4, 64
dcl_thread_group 8, 8, 1
store_structured g0.x, vThreadIDInGroupFlattened.x, l(0), l(0)
sync_g_t
ult r0.xy, vThreadID.xy, cb0[0].xy
and r0.x, r0.y, r0.x
if_nz r0.x
mov r0.xy, vThreadID.xy
mov r0.zw, l(0, 0, 0, 0)
ld_indexable(texture2d)(float,float,float,float) r0.xyz, r0.xyz, t0.xyz
dp3 r0.w, r0.xyz, l(0.212599993, 0.715200007, 0.0722000003, 0)
lt r1.x, r0.w, l(0.0000999999975)
log r0.w, r0.w
add r0.w, r0.w, -cb0[0].z
mul_sat r0.w, r0.w, cb0[0].w
mad r0.w, r0.w, l(62), l(1)
ftou r0.w, r0.w
movc r1.x, r1.x, l(0), r0.w
mov r1.y, l(0)
atomic_iadd g0, r1.xyxx, l(1)
ld_uav_typed_indexable(texture2d)(float,float,float,float) r1.xyz, vThreadID.xyy, u0.xyz
add r0.xyz, r0.xyz, -r1.xyz
mad r0.xyz, r0.xyz, l(0.100000001, 0.100000001, 0.100000001, 0), r1.xyz
mov r0.w, l(1)
store_uav_typed u0, vThreadID.xyyy, r0
endif
sync_g_t
ld_structured r0.x, vThreadIDInGroupFlattened.x, l(0), g0.x
if_nz r0.x
mov r1.x, vThreadIDInGroupFlattened.x
mov r1.y, l(0)
atomic_iadd u1, r1.xyxx, r0.x
endif
if_z vThreadIDInGroupFlattened.x
imm_atomic_iadd r0.x, u2, l(0), l(1)
ishl r0.x, r0.x, l(2)
iadd r0.x, r0.x, l(4)
ishl r0.y, vThreadID.y, l(16)
or r0.y, r0.y, vThreadID.x
store_raw u2.x, r0.x, r0.y
endif
ret
