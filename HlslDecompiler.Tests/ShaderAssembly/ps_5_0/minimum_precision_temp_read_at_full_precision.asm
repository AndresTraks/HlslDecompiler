ps_5_0
dcl_globalFlags refactoringAllowed | enableMinimumPrecision
dcl_input_ps linear v0
dcl_input_ps linear v1
dcl_output o0
dcl_temps 1
mad r0, v0, v0, v0
add [precise] o0, r0, v1
ret
