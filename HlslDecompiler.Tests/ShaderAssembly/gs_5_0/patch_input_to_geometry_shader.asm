gs_5_0
dcl_globalFlags refactoringAllowed
dcl_input v[3][0].xyz
dcl_input v[3][1].xy
dcl_temps 1
dcl_inputprimitive patch3
dcl_stream m0
dcl_outputtopology trianglestrip
dcl_output_siv o0, position
dcl_output o1.xy
dcl_maxout 3
mov r0.x, l(0)
loop
ige r0.y, r0.x, l(3)
breakc_nz r0.y
mul r0.yz, l(0, 0.5, 0.5, 0), v[r0.x][1].xy
mov o0.xyz, v[r0.x][0].xyz
mov o0.w, l(1)
mov o1.xy, r0.yz
emit_stream m0
iadd r0.x, r0.x, l(1)
endloop
ret
