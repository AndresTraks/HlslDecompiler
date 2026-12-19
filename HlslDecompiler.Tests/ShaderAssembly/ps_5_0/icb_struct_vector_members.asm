ps_5_0
dcl_globalFlags refactoringAllowed
dcl_immediateConstantBuffer { { 1, 2, 0, 0 }, { 3, 0, 0, 0 }, { 4, 5, 6, 0 }, { 7, 8, 0, 0 }, { 9, 0, 0, 0 }, { 10, 11, 12, 0 } }
dcl_input_ps constant v0.x
dcl_output o0
dcl_temps 2
imul null, r0.x, v0.x, l(3)
add r1.xy, icb[r0.x].xy, icb[r0.x + 1].xx
mov r1.zw, icb[r0.x + 2].xy
add o0, r1, icb[r0.x + 2].z
ret
