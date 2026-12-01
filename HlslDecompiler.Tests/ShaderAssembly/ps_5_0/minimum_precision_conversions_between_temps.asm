ps_5_0
dcl_globalFlags refactoringAllowed | enableMinimumPrecision
dcl_input_ps linear v0
dcl_input_ps linear v1
dcl_output o0
dcl_temps 1
mad r0, v0, v0, v1
add [precise] r0, r0, l(1.5, 1.5, 1.5, 1.5)
mul [precise] r0, r0, l(3, 3, 3, 3)
add [precise] o0, r0, l(2, 2, 2, 2)
ret
