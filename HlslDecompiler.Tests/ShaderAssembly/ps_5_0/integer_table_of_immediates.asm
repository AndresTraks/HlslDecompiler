ps_5_0
dcl_globalFlags refactoringAllowed
dcl_input_ps constant v0.x
dcl_input_ps constant v0.y
dcl_output o0.x
dcl_temps 1
dcl_indexableTemp x0[3], 4
dcl_indexableTemp x1[3], 4
mov x0[0].x, l(1)
mov x0[1].x, l(2)
mov x0[2].x, l(3)
mov x1[0].x, l(4)
mov x1[1].x, l(5)
mov x1[2].x, l(6)
mov r0.xy, v0.xy
mov r0.x, x0[r0.x].x
mov r0.y, x1[r0.y].x
iadd o0.x, r0.y, r0.x
ret
