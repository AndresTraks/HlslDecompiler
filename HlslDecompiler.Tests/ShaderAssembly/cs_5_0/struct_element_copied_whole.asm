cs_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_structured t0, 32
dcl_uav_structured u0, 32
dcl_uav_structured u1, 32
dcl_input vThreadID.x
dcl_temps 3
dcl_thread_group 64, 1, 1
ld_structured_indexable(structured_buffer, stride=32)(mixed,mixed,mixed,mixed) r0, vThreadID.x, l(0), t0
ld_structured_indexable(structured_buffer, stride=32)(mixed,mixed,mixed,mixed) r1, vThreadID.x, l(16), t0
and r2.x, r1.w, l(0x00000001)
if_nz r2.x
imm_atomic_alloc r2.x, u1
store_structured u1, r2.x, l(0), r0
store_structured u1, r2.x, l(16), r1
endif
store_structured u0, vThreadID.x, l(0), r0
store_structured u0, vThreadID.x, l(16), r1
ret
