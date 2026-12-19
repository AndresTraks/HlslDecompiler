ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[17], dynamicIndexed
dcl_input_ps linear v0
dcl_output o0
dcl_temps 1
lt r0.x, v0.w, cb0[16].x
movc r0.x, r0.x, l(0), l(4)
dp4 o0.x, v0, cb0[r0.x + 2]
dp4 o0.y, v0, cb0[r0.x + 6]
mov o0.zw, l(0, 0, 0, 1)
ret
