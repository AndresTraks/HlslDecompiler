cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_resource_texture2d (float,float,float,float) t0
dcl_uav_structured u0, 4
dcl_input vThreadID.xy
dcl_temps 3
dcl_thread_group 8, 8, 1
mov r0.xy, vThreadID.xy
mov r0.zw, l(0, 0, 0, 0)
ld_indexable(texture2d)(float,float,float,float) r0.x, r0.x, t0.x
iadd r1, vThreadID.xyxy, l(0, 1, 1, 0)
mov r2.xy, r1.zw
mov r2.zw, l(0, 0, 0, 0)
ld_indexable(texture2d)(float,float,float,float) r0.y, r2.y, t0.x
mov r1.zw, l(0, 0, 0, 0)
ld_indexable(texture2d)(float,float,float,float) r0.z, r1.z, t0.x
add r0.yz, -r0.yz, r0.xx
ge r0.y, |r0.y|, |r0.z|
ishl r0.z, vThreadID.y, l(8)
bfi r0.z, l(1), l(0), r0.y, r0.z
store_structured u0.x, vThreadID.x, l(0), r0.z
lt r0.x, cb0[0].x, r0.x
if_nz r0.x
iadd r0.x, vThreadID.x, l(64)
and r0.y, r0.y, l(2)
or r0.y, r0.y, vThreadID.x
store_structured u0.x, r0.x, l(0), r0.y
endif
ret
