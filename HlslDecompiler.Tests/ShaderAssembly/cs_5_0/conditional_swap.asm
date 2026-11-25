cs_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_structured t0, 16
dcl_uav_structured u0, 16
dcl_input vThreadID.x
dcl_temps 3
dcl_thread_group 4, 1, 1
iadd r0.x, vThreadID.x, l(4)
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r0, r0.x, l(0), t0
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r1, vThreadID.x, l(0), t0
lt r2.x, r1.w, r0.w
swapc r0, r1, r2.x, r0, r1
mad r0, r1, l(2, 2, 2, 2), r0
store_structured u0, vThreadID.x, l(0), r0
ret
