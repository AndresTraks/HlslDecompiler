cs_5_0
dcl_globalFlags refactoringAllowed | enableDoublePrecisionFloatOps
dcl_resource_structured t0, 24
dcl_resource_structured t1, 32
dcl_uav_structured u0, 8
dcl_input vThreadID.x
dcl_temps 2
dcl_thread_group 4, 1, 1
ld_structured_indexable(structured_buffer, stride=24)(mixed,mixed,mixed,mixed) r0.xy, vThreadID.xx, l(16), t0.xy
ld_structured_indexable(structured_buffer, stride=32)(mixed,mixed,mixed,mixed) r1, vThreadID.x, l(16), t1
dadd r0.xy, r0.xy, r1.xy
dtof r1.y, r1.zw
dtof r1.x, r0.xy
store_structured u0.xy, vThreadID.xx, l(0), r1.xy
ret
