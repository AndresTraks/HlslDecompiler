cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[2], immediateIndexed
dcl_uav_structured u0, 16
dcl_temps 1
dcl_thread_group 1, 1, 1
imm_atomic_alloc r0.x, u0
store_structured u0, r0.x, l(0), cb0[1]
ret
