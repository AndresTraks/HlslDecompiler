cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[6], dynamicIndexed
dcl_uav_structured u0, 16
dcl_input vThreadID.x
dcl_temps 2
dcl_thread_group 4, 1, 1
udiv null, r0.x, vThreadID.x, l(3)
add r1, cb0[r0.x], cb0[r0.x + 3]
add r0, r1, cb0[r0.x + 3].y
store_structured u0, vThreadID.x, l(0), r0
ret
