ps_5_0
dcl_globalFlags refactoringAllowed | enableMinimumPrecision
dcl_constantbuffer CB0[1], immediateIndexed
dcl_input_ps linear v0.x
dcl_input_ps linear v1.x
dcl_output o0
dcl_temps 2
ftou r0.x, v0.x
xor r0.x, r0.x, cb0[0].x
and r0.y, r0.x, l(1)
ushr r0.x, r0.x, l(1)
utof r1.xy, r0.yx
mul r1.xy, r1.xy, v1.xx
mov o0.xy, r1.xy
mov o0.zw, l(0, 0, 0, 1)
ret
