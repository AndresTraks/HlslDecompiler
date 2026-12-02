cs_5_0
dcl_globalFlags refactoringAllowed | enableDoublePrecisionFloatOps
dcl_uav_structured u0, 48
dcl_uav_structured u1, 16
dcl_input vThreadID.x
dcl_temps 2
dcl_thread_group 4, 1, 1
mov r0.x, vThreadID.x
mov r0.y, l(12)
atomic_iadd u0, r0.xyxx, l(1)
ld_structured_indexable(structured_buffer, stride=48)(mixed,mixed,mixed,mixed) r0, vThreadID.x, l(24), u0
dtof r1.x, r0.xy
ld_structured_indexable(structured_buffer, stride=48)(mixed,mixed,mixed,mixed) r0.y, vThreadID.x, l(0), u0.x
ld_structured_indexable(structured_buffer, stride=48)(mixed,mixed,mixed,mixed) r0.x, vThreadID.x, l(40), u0.x
add r0, r0.zwxy, r1.x
store_structured u1, vThreadID.x, l(0), r0
ret
