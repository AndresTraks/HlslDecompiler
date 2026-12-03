ps_5_0
dcl_globalFlags refactoringAllowed | enableMinimumPrecision
dcl_constantbuffer CB0[2], immediateIndexed
dcl_input_ps linear v0
dcl_output o0
dcl_temps 2
countbits r0.x, cb0[1].x
utof r1.x, r0.x
add r1.x, r1.x, cb0[0].x
rsq r1.x, r1.x
itof r1.y, cb0[1].y
mad o0, v0, r1.x, r1.y
ret
