cs_5_0
dcl_globalFlags refactoringAllowed
dcl_uav_structured_opc u0, 4
dcl_uav_structured_opc u1, 4
dcl_uav_structured u2, 4
dcl_input vThreadID.x
dcl_temps 1
dcl_thread_group 8, 1, 1
imm_atomic_alloc r0.x, u0
and r0.x, vThreadID.x, l(1)
if_nz r0.x
imm_atomic_consume r0.x, u1
endif
utof r0.x, vThreadID.x
store_structured u2.x, vThreadID.x, l(0), r0.x
ret
