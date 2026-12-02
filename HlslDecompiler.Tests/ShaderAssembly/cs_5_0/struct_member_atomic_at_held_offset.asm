cs_5_0
dcl_globalFlags refactoringAllowed | enableDoublePrecisionFloatOps
dcl_uav_structured u0, 40
dcl_uav_structured u1, 16
dcl_input vThreadID.x
dcl_temps 2
dcl_thread_group 4, 1, 1
mov r0.x, vThreadID.x
mov r0.y, l(20)
atomic_iadd u0, r0.xyxx, l(1)
ld_structured_indexable(structured_buffer, stride=40)(mixed,mixed,mixed,mixed) r0.xyz, vThreadID.xxx, l(28), u0.xyz
ld_structured_indexable(structured_buffer, stride=40)(mixed,mixed,mixed,mixed) r1.xyz, vThreadID.xxx, l(0), u0.xyz
mov r0.w, r1.z
dtof r1.x, r1.xy
add r0, r0, r1.x
store_structured u1, vThreadID.x, l(0), r0
ret
