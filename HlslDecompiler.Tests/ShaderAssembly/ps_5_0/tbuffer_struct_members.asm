ps_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_buffer (mixed,mixed,mixed,mixed) t0
dcl_input_ps linear v0
dcl_output o0
dcl_temps 2
ld_indexable(buffer)(mixed,mixed,mixed,mixed) r0, l(2, 2, 2, 2), t0
itof r0, r0
ld_indexable(buffer)(mixed,mixed,mixed,mixed) r1, l(1, 1, 1, 1), t0
mad r0, v0, r1, r0
ld_indexable(buffer)(mixed,mixed,mixed,mixed) r1, l(0, 0, 0, 0), t0
add o0, r0, r1
ret
