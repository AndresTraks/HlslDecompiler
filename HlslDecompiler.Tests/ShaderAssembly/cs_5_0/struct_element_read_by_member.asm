cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_uav_structured u0, 32
dcl_uav_structured u1, 32
dcl_input vThreadID.x
dcl_temps 3
dcl_thread_group 64, 1, 1
ld_structured_indexable(structured_buffer, stride=32)(mixed,mixed,mixed,mixed) r0, vThreadID.x, l(0), u0
ld_structured_indexable(structured_buffer, stride=32)(mixed,mixed,mixed,mixed) r1, vThreadID.x, l(16), u0
mad r1.y, -cb0[0].x, l(9.80000019), r1.y
mad r2.xyz, r1.xyz, cb0[0].xxx, r0.xyz
add r2.w, r0.w, -cb0[0].x
lt r0.x, r2.w, l(0)
and r0.x, r0.x, l(2)
or r1.w, r0.x, r1.w
store_structured u0, vThreadID.x, l(0), r2
store_structured u0.x, vThreadID.x, l(20), r1.y
store_structured u0.x, vThreadID.x, l(28), r1.w
lt r0.x, l(0), r2.w
if_nz r0.x
imm_atomic_alloc r0.x, u1
store_structured u1, r0.x, l(0), r2
store_structured u1, r0.x, l(16), r1
endif
ret
