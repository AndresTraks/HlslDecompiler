ps_4_0
dcl_immediateConstantBuffer { { 1, 0, 0, 0 }, { 0, 1, 0, 0 }, { 0, 0, 1, 0 }, { 0, 0, 0, 1 }, { 0.5, 0.5, 0, 0 }, { 0, 0, 0.5, 0.5 } }
dcl_constantbuffer CB0[1], immediateIndexed
dcl_input_ps constant v0.x
dcl_output o0
dcl_temps 1
udiv null, r0.x, v0.x, l(6)
dp4 o0, cb0[0], icb[r0.x]
ret
