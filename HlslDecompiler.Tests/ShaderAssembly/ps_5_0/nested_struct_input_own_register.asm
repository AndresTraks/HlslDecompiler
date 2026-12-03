ps_5_0
dcl_globalFlags refactoringAllowed
dcl_input_ps linear v0.x
dcl_input_ps linear v0.y
dcl_input_ps linear v1.x
dcl_output o0.x
dcl_temps 1
add r0.x, v0.x, v1.x
add o0.x, r0.x, v0.y
ret
