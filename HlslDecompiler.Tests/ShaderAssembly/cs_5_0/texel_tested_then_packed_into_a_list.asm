cs_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_texture2d (float,float,float,float) t0
dcl_uav_structured u0, 4
dcl_uav_structured u1, 8
dcl_uav_structured u2, 4
dcl_input vThreadID.xy
dcl_temps 3
dcl_thread_group 8, 8, 1
mov r0.xy, vThreadID.xy
mov r0.zw, l(0, 0, 0, 0)
ld_indexable(texture2d)(float,float,float,float) r0.xyz, r0.xyz, t0.xyw
lt r0.z, r0.z, l(0.00999999978)
if_nz r0.z
ret
endif
imm_atomic_iadd r1.x, u2, l(0, 0, 0, 0), l(1)
uge r0.z, r1.x, l(65536)
if_nz r0.z
ret
endif
ishl r0.z, vThreadID.y, l(10)
iadd r2.x, r0.z, vThreadID.x
mov r2.y, l(0)
imm_atomic_exch r2.x, u0, r2.xyxx, r1.x
f32tof16 r0.xy, r0.xy
imad r2.y, r0.y, l(65536), r0.x
store_structured u1.xy, r1.xx, l(0), r2.xy
ret
