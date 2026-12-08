ps_5_0
dcl_globalFlags refactoringAllowed | enableMinimumPrecision
dcl_constantbuffer CB0[1], immediateIndexed
dcl_input_ps linear v0
dcl_input_ps linear v1
dcl_output o0
dcl_temps 1
mad r0, v1, v0, cb0[0]
mov o0, r0
ret
