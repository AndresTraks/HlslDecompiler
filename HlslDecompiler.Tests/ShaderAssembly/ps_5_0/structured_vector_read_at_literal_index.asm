ps_5_0
dcl_globalFlags refactoringAllowed
dcl_uav_structured u1, 48
dcl_output o0
dcl_temps 2
ld_structured_indexable(structured_buffer, stride=48)(mixed,mixed,mixed,mixed) r0, l(0), l(0), u1
add r0, r0, l(1, 11, 1, 1)
ld_structured_indexable(structured_buffer, stride=48)(mixed,mixed,mixed,mixed) r1, l(0), l(16), u1
add r0, r0, r1
ld_structured_indexable(structured_buffer, stride=48)(mixed,mixed,mixed,mixed) r1, l(0), l(32), u1
add o0, r0, r1
ret
