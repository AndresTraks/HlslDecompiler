cs_5_0
dcl_globalFlags refactoringAllowed | enableDoublePrecisionFloatOps
dcl_resource_structured t0, 4
dcl_uav_structured u0, 8
dcl_input vThreadID.x
dcl_temps 2
dcl_thread_group 64, 1, 1
iadd r0.x, vThreadID.x, l(1)
ld_structured_indexable(structured_buffer, stride=4)(mixed,mixed,mixed,mixed) r0.x, r0.x, l(0), t0.x
ld_structured_indexable(structured_buffer, stride=4)(mixed,mixed,mixed,mixed) r0.z, vThreadID.x, l(0), t0.x
ftod r0, r0.xz
dadd r1.xy, -r0.xy, r0.zw
dmul r0.xy, r0.xy, r0.zw
dmul r0.zw, r1.xyxy, d(0.000000l, 0.500000l)
dadd r0.xy, r0.zw, r0.xy
store_structured u0.xy, vThreadID.xx, l(0), r0.xy
ret
