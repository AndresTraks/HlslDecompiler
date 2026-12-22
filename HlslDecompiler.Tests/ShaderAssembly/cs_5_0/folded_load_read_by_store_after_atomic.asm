cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[2], immediateIndexed
dcl_resource_structured t0, 16
dcl_uav_structured u0, 16
dcl_uav_raw u1
dcl_input vThreadID.x
dcl_temps 2
dcl_thread_group 64, 1, 1
uge r0.x, vThreadID.x, cb0[1].x
if_nz r0.x
ret
endif
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r0, vThreadID.x, l(0), t0
add r1.w, r0.w, -cb0[0].x
ge r0.w, l(0), r1.w
if_nz r0.w
ret
endif
mad r1.xyz, cb0[0].yzw, cb0[0].xxx, r0.xyz
imm_atomic_iadd r0.x, u1, l(0), l(1)
store_structured u0, r0.x, l(0), r1
ret
