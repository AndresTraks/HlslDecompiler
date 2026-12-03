ps_5_0
dcl_globalFlags refactoringAllowed | enableMinimumPrecision
dcl_resource_structured t0, 16
dcl_input_ps constant v0.x
dcl_output o0.xy
dcl_temps 2
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r0.xy, v0.xx, l(8), t0.xy
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r1.xy, v0.xx, l(0), t0.xy
iadd r0.x, r0.x, r1.x
iadd r1.z, r1.y, r0.x
iadd r0.x, r1.y, r1.x
utof o0.y, r0.x
iadd r0.x, r0.y, r1.z
itof o0.x, r0.x
ret
