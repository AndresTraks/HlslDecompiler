cs_5_1
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_uav_structured u0, 32
dcl_uav_structured u1, 32
dcl_uav_structured u2, 32
dcl_input vThreadID.x
dcl_temps 4
dcl_thread_group 64, 1, 1
mov r0.xy, cb0[0].yz
ld_structured r1, vThreadID.x, l(0), u[r0.x + 0]
ld_structured r2, vThreadID.x, l(16), u[r0.x + 0]
mad r3.xyz, r2.xyz, cb0[0].xxx, r1.xyz
add r3.w, r1.w, -cb0[0].x
store_structured u[r0.y + 0], vThreadID.x, l(0), r3
store_structured u[r0.y + 0], vThreadID.x, l(16), r2
store_structured u[r0.x + 0].x, vThreadID.x, l(12), l(0)
ret
