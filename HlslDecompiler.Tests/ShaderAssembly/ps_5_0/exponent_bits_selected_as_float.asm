ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_output o0
dcl_temps 4
max r0, cb0[0], l(1, 1, 1, 1)
min r0, r0, l(64, 64, 64, 64)
and r1, r0, l(8388607, 8388607, 8388607, 8388607)
and r2, r0, l(2139095040, 2139095040, 2139095040, 2139095040)
iadd r3, r2, l(8388608, 8388608, 8388608, 8388608)
movc r1, r1, r3, r2
mad r0, r1, l(3, 3, 3, 3), r0
add o0, r2, r0
ret
