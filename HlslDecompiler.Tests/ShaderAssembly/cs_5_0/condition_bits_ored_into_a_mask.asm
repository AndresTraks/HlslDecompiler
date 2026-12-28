cs_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_texture2d (float,float,float,float) t0
dcl_uav_typed_texture2d (uint,uint,uint,uint) u0
dcl_uav_structured u1, 4
dcl_input vThreadID.xy
dcl_temps 2
dcl_thread_group 8, 8, 1
mov r0.xy, vThreadID.xy
mov r0.zw, l(0, 0, 0, 0)
ld_indexable(texture2d)(float,float,float,float) r0.xyz, r0.xyz, t0.xyz
lt r0.xyz, l(0.5, 0.5, 0.5, 0), r0.xyz
and r0.w, r0.x, l(1)
bfi r0.x, l(1), l(0), r0.x, l(2)
movc r0.x, r0.y, r0.x, r0.w
iadd r0.y, r0.x, l(4)
movc r0.x, r0.z, r0.y, r0.x
if_nz r0.x
ushr r0.yz, vThreadID.xy, l(0, 1, 1, 0)
bfi r1.xy, l(1, 1, 0, 0), l(2, 3, 0, 0), vThreadID.xy, l(0, 0, 0, 0)
iadd r0.w, r1.y, r1.x
ishl r0.w, r0.x, r0.w
atomic_or u0, r0.yzyy, r0.w
atomic_or u1, l(0, 0, 0, 0), r0.x
endif
not r0.x, r0.x
imm_atomic_and r0.x, u1, l(1, 0, 0, 0), r0.x
atomic_xor u1, l(2, 0, 0, 0), r0.x
ret
