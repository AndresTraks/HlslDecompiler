cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_resource_structured t0, 16
dcl_uav_structured u0, 16
dcl_input vThreadID.x
dcl_temps 2
dcl_thread_group 64, 1, 1
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r0, vThreadID.x, l(0), t0
add r1.xyz, r0.xyz, -cb0[0].xyz
lt r1.w, l(0), r0.w
dp3 r1.x, r1.xyz, r1.xyz
mul r1.y, cb0[0].w, cb0[0].w
lt r1.x, r1.x, r1.y
and r1.x, r1.x, r1.w
if_nz r1.x
imm_atomic_alloc r1.x, u0
store_structured u0, r1.x, l(0), r0
endif
ret
