cs_5_1
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_uav_structured u0, 32
dcl_uav_structured u1, 32
dcl_uav_structured u2, 32
dcl_uav_structured u3, 32
dcl_uav_structured u4, 32
dcl_uav_structured u5, 32
dcl_input vThreadID.x
dcl_temps 4
dcl_thread_group 64, 1, 1
mov r0.xy, cb0[0].xy
ld_structured r1, vThreadID.x, l(0), u[r0.x + 0]
ld_structured r2, vThreadID.x, l(16), u[r0.x + 0]
store_structured u[r0.y + 0], vThreadID.x, l(0), r1
store_structured u[r0.y + 0], vThreadID.x, l(16), r2
iadd r0.y, vThreadID.x, l(1)
ld_structured r0.z, r0.y, l(12), u[r0.x + 0].x
add r0.z, r0.z, cb0[0].w
store_structured u[r0.x + 0].x, r0.y, l(12), r0.z
and r0.x, r2.w, l(1)
if_nz r0.x
mov r0.x, cb0[0].z
imm_atomic_alloc r3.x, u[r0.x + 4]
store_structured u[r0.x + 4], r3.x, l(0), r1
store_structured u[r0.x + 4], r3.x, l(16), r2
endif
ret
