cs_5_1
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[2], immediateIndexed
dcl_resource_raw t0
dcl_uav_structured u0, 32
dcl_uav_structured u1, 32
dcl_uav_structured u2, 32
dcl_input vThreadID.x
dcl_temps 4
dcl_thread_group 64, 1, 1
ishl r0.x, cb0[1].x, l(2)
ld_raw r0.x, r0.x, t0.x
uge r0.x, vThreadID.x, r0.x
if_nz r0.x
ret
endif
mov r0.x, cb0[1].x
ld_structured r1, vThreadID.x, l(0), u[r0.x + 0]
ld_structured r2, vThreadID.x, l(16), u[r0.x + 0]
mad r2.xyz, cb0[0].yzw, cb0[0].xxx, r2.xyz
mad r3.xyz, r2.xyz, cb0[0].xxx, r1.xyz
add r3.w, r1.w, -cb0[0].x
store_structured u[r0.x + 0], vThreadID.x, l(0), r3
store_structured u[r0.x + 0], vThreadID.x, l(16), r2
ret
