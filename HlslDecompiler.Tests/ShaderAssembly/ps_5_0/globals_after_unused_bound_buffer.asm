ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB1[1], immediateIndexed
dcl_constantbuffer CB2[1], immediateIndexed
dcl_input_ps linear v0
dcl_output o0
dcl_temps 1
mul r0, v0, cb2[0]
mul o0, r0, cb1[0].x
ret
