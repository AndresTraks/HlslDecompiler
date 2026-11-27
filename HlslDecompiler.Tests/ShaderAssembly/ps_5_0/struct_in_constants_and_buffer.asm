ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[2], immediateIndexed
dcl_resource_structured t0, 28
dcl_input_ps_siv linear noperspective v0.x, position
dcl_output o0
dcl_temps 2
ftou r0.x, v0.x
ld_structured_indexable(structured_buffer, stride=28)(mixed,mixed,mixed,mixed) r0.yzw, r0.xxx, l(16), t0.xyz
ld_structured_indexable(structured_buffer, stride=28)(mixed,mixed,mixed,mixed) r1, r0.x, l(0), t0
dp3 r0.x, cb0[1].xyz, r0.yzw
mad o0, cb0[0], r0.x, r1
ret
