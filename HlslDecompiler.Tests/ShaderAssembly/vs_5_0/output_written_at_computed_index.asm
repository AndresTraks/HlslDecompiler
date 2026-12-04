vs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[2], immediateIndexed
dcl_input v0.x
dcl_output o0.x
dcl_output o1.x
dcl_output o2.x
dcl_output o3.x
dcl_output_siv o4, position
dcl_temps 1
dcl_indexrange o0 4
mov o0.x, l(0)
mov o1.x, l(1)
mov o2.x, l(2)
mov o3.x, l(3)
mov r0.x, v0.x
mov o[r0.x].x, cb0[1].x
mov o4, cb0[0]
ret
