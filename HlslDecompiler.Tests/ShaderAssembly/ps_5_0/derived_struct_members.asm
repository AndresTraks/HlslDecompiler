ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[2], immediateIndexed
dcl_resource_structured t0, 24
dcl_input_ps constant v0.x
dcl_output o0
dcl_temps 1
ld_structured_indexable(structured_buffer, stride=24)(mixed,mixed,mixed,mixed) r0.x, v0.x, l(16), t0.x
mad o0, cb0[0], cb0[1].y, r0.x
ret
