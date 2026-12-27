cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[7], immediateIndexed
dcl_resource_structured t0, 16
dcl_uav_raw u0
dcl_uav_structured u1, 8
dcl_input vThreadID.x
dcl_temps 2
dcl_thread_group 64, 1, 1
uge r0.x, vThreadID.x, cb0[6].x
if_nz r0.x
ret
endif
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r0, vThreadID.x, l(0), t0
dp3 r1.x, cb0[0].xyz, r0.xyz
add r1.x, r1.x, cb0[0].w
dp3 r1.y, cb0[1].xyz, r0.xyz
add r1.y, r1.y, cb0[1].w
lt r1.xy, -r0.ww, r1.xy
and r1.x, r1.y, r1.x
dp3 r1.y, cb0[2].xyz, r0.xyz
add r1.y, r1.y, cb0[2].w
lt r1.y, -r0.w, r1.y
and r1.x, r1.y, r1.x
dp3 r1.y, cb0[3].xyz, r0.xyz
add r1.y, r1.y, cb0[3].w
lt r1.y, -r0.w, r1.y
and r1.x, r1.y, r1.x
dp3 r1.y, cb0[4].xyz, r0.xyz
add r1.y, r1.y, cb0[4].w
lt r1.y, -r0.w, r1.y
and r1.x, r1.y, r1.x
dp3 r0.x, cb0[5].xyz, r0.xyz
add r0.x, r0.x, cb0[5].w
lt r0.x, -r0.w, r0.x
and r0.x, r0.x, r1.x
if_nz r0.x
imm_atomic_iadd r0.x, u0, l(0), l(1)
imm_atomic_alloc r1.x, u1
mov r0.y, vThreadID.x
store_structured u1.xy, r1.xx, l(0), r0.yx
endif
ret
