vs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[5], dynamicIndexed
dcl_input v0
dcl_output_siv o0, position
dcl_output o1.xy
dcl_output o2.xy
dcl_output o3.xy
dcl_output o4.xy
dcl_temps 1
dcl_indexrange o1 4
mov r0.x, l(0)
loop
uge r0.y, r0.x, cb0[0].x
breakc_nz r0.y
mov o[r0.x + 1].xy, cb0[r0.x + 1].xy
iadd r0.x, r0.x, l(1)
endloop
mov o0, v0
ret
