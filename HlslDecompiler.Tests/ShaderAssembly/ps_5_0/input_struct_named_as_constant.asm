ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_input_ps linear v0
dcl_input_ps linear v1
dcl_output o0
mad o0, v0, cb0[0].x, v1
ret
