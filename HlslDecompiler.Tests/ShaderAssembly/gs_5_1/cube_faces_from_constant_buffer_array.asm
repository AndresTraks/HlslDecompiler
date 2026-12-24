gs_5_1
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[4], dynamicIndexed
dcl_constantbuffer CB1[4], dynamicIndexed
dcl_constantbuffer CB2[4], dynamicIndexed
dcl_constantbuffer CB3[4], dynamicIndexed
dcl_constantbuffer CB4[4], dynamicIndexed
dcl_constantbuffer CB5[4], dynamicIndexed
dcl_input v[3][0]
dcl_temps 2
dcl_inputprimitive triangle
dcl_stream m0
dcl_outputtopology trianglestrip
dcl_output_siv o0, position
dcl_output_siv o1.x, rendertarget_array_index
dcl_maxout 18
mov r0.x, l(0)
loop
uge r0.y, r0.x, l(6)
breakc_nz r0.y
mov r0.y, l(0)
loop
uge r0.z, r0.y, l(3)
breakc_nz r0.z
dp4 r0.z, v[r0.y][0], cb[r0.x + 0][0]
dp4 r0.w, v[r0.y][0], cb[r0.x + 0][1]
dp4 r1.x, v[r0.y][0], cb[r0.x + 0][2]
dp4 r1.y, v[r0.y][0], cb[r0.x + 0][3]
mov o0.x, r0.z
mov o0.y, r0.w
mov o0.z, r1.x
mov o0.w, r1.y
mov o1.x, r0.x
emit_stream m0
iadd r0.y, r0.y, l(1)
endloop
cut_stream m0
iadd r0.x, r0.x, l(1)
endloop
ret
