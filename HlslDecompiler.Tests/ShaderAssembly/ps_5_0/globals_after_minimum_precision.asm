ps_5_0
dcl_globalFlags refactoringAllowed | enableMinimumPrecision
dcl_constantbuffer CB0[2], immediateIndexed
dcl_output o0
dcl_temps 1
ushr r0.x, cb0[1].x, cb0[1].y
utof o0.y, r0.x
utof o0.zw, cb0[1].zw
mov o0.x, cb0[0].x
ret
