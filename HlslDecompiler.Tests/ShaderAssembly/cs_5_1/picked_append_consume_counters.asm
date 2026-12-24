cs_5_1
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_uav_typed_buffer (float,float,float,float) u0
dcl_uav_structured u2, 16
dcl_uav_structured u3, 16
dcl_uav_structured u4, 4
dcl_uav_structured u5, 4
dcl_input vThreadID.x
dcl_temps 3
dcl_thread_group 64, 1, 1
mov r0.x, cb0[0].x
imm_atomic_consume r1.x, u[r0.x + 2]
ld_structured r2.x, r1.x, l(0), u[r0.x + 2].x
ld_structured r2.y, r1.x, l(4), u[r0.x + 2].x
ld_structured r2.z, r1.x, l(8), u[r0.x + 2].x
ld_structured r2.w, r1.x, l(12), u[r0.x + 2].x
mov r0.x, cb0[0].y
imm_atomic_alloc r1.x, u[r0.x + 4]
store_structured u[r0.x + 4].x, r1.x, l(0), vThreadID.x
store_uav_typed u0, vThreadID.x, r2
ret
