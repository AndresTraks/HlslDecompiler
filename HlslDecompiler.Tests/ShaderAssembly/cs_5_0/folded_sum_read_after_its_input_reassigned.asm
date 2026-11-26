cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_resource_structured t0, 16
dcl_uav_structured u0, 16
dcl_uav_structured u1, 16
dcl_input vThreadID.x
dcl_temps 2
dcl_thread_group 64, 1, 1
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r0.x, vThreadID.x, l(0), t0.x
if_nz cb0[0].x
iadd r0.z, vThreadID.x, l(1)
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r0.z, r0.z, l(0), t0.x
add r0.w, r0.z, r0.z
mad r0.z, r0.z, l(2), r0.x
lt r1.x, r0.z, l(0.00999999978)
mul r0.xy, r0.zz, l(0.25, 3, 0, 0)
sqrt r0.z, r0.z
movc r0.y, r1.x, r0.y, r0.z
store_structured u0, vThreadID.x, l(0), r0.y
store_structured u1, vThreadID.x, l(0), r0.w
endif
iadd r0.y, vThreadID.x, l(64)
store_structured u1, r0.y, l(0), r0.x
ret
