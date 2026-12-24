ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[3], immediateIndexed
dcl_output o0
dcl_temps 1
and r0.x, cb0[2].x, l(0x00000001)
movc o0, r0.x, cb0[0], cb0[1]
ret
