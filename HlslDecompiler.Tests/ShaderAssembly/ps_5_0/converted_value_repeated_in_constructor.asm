ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_input_ps linear v0.x
dcl_output o0
dcl_temps 1
add r0.x, cb0[0].x, l(3)
ftou r0.x, r0.x
utof o0.xyw, r0.xxx
mov o0.z, v0.x
ret
