ps_5_0
dcl_globalFlags refactoringAllowed | enableMinimumPrecision
dcl_constantbuffer CB0[1], immediateIndexed
dcl_input_ps linear v0
dcl_output o0
dcl_temps 1
add [precise] r0, cb0[0], l(2, 2, 2, 2)
add [precise] r0, r0, l(2, 2, 2, 2)
add [precise] r0, r0, l(3, 3, 3, 3)
add [precise] o0, r0, v0
ret
