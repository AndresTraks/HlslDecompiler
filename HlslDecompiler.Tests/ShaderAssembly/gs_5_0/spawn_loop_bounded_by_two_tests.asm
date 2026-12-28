gs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_input v[1][0]
dcl_input v[1][1].x
dcl_temps 3
dcl_inputprimitive point
dcl_stream m0
dcl_outputtopology pointlist
dcl_output o0
dcl_output o1.x
dcl_maxout 8
add r0.x, -cb0[0].x, v[0][1].x
lt r0.y, l(0), r0.x
if_nz r0.y
mov o0, v[0][0]
mov o1.x, r0.x
emit_stream m0
endif
lt r0.x, l(10), v[0][1].x
if_nz r0.x
mov r0.yzw, l(0, 0, 0, 0)
mov r1.x, l(0)
loop
ult r1.y, r1.x, cb0[0].y
ult r1.z, r1.x, l(7)
and r1.y, r1.z, r1.y
breakc_z r1.y
utof r0.x, r1.x
add r2, r0, v[0][0]
mov o0, r2
mov o1.x, l(5)
emit_stream m0
iadd r1.x, r1.x, l(1)
endloop
endif
ret
