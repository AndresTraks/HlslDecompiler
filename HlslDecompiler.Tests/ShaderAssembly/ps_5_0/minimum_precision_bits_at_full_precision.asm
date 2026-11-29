ps_5_0
dcl_globalFlags refactoringAllowed | enableMinimumPrecision
dcl_constantbuffer CB0[2], immediateIndexed
dcl_input_ps linear v0.x
dcl_input_ps linear v0.yz
dcl_output o0
dcl_temps 1
mov r0.x, cb0[0].x
bfi o0.y, l(23), l(0), r0.x, l(1056964608)
mov r0.xyz, v0.xyz
xor r0.yz, r0.yz, cb0[1].xx
itof o0.x, r0.x
utof o0.zw, r0.yz
ret
