cs_5_1
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_uav_structured u0, 32
dcl_uav_structured u1, 32
dcl_uav_structured u2, 32
dcl_input vThreadID.x
dcl_temps 5
dcl_thread_group 64, 1, 1
mov r0.xw, cb0[0].yz
ld_structured r1, vThreadID.x, l(0), u[r0.x + 0]
ld_structured r0.xyz, vThreadID.xxx, l(16), u[r0.x + 0].xyz
ld_structured r2, vThreadID.x, l(0), u[r0.w + 0]
ld_structured r3, vThreadID.x, l(16), u[r0.w + 0]
add r2.xyz, -r1.xyz, r2.xyz
mad r4.xyz, cb0[0].xxx, r2.xyz, r1.xyz
add r1.xyz, -r0.xyz, r3.xyz
mad r3.xyz, cb0[0].xxx, r1.xyz, r0.xyz
max r4.w, r1.w, r2.w
store_structured u[r0.w + 0], vThreadID.x, l(0), r4
store_structured u[r0.w + 0], vThreadID.x, l(16), r3
ret
