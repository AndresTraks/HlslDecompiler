cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_uav_typed_texture2d (uint,uint,uint,uint) u0
dcl_uav_structured u1, 8
dcl_uav_raw u2
dcl_input vThreadID.xy
dcl_temps 3
dcl_thread_group 8, 8, 1
imm_atomic_iadd r0.x, u2, l(0), l(1)
uge r0.y, r0.x, cb0[0].x
if_nz r0.y
ret
endif
imm_atomic_exch r1.x, u0, vThreadID.xyxx, r0.x
iadd r0.yz, vThreadID.xy, l(0, 1, 0, 0)
imm_atomic_cmp_exch r2.x, u0, r0.yzyy, l(-1), r0.x
iadd r0.y, vThreadID.y, vThreadID.x
utof r0.y, r0.y
mul r0.y, r0.y, cb0[0].y
ieq r0.z, r2.x, l(-1)
and r0.z, r0.z, l(1)
or r1.y, r0.z, r0.y
store_structured u1.xy, r0.xx, l(0), r1.xy
ret
